-- Install once as sysadmin. The first scheduled run is at 22:00 server time.
-- The procedure controls the monthly calculation window through its parameter defaults.
USE msdb;
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @name sysname=N'NSRetail - Average Cost Price Calculation',
        @id uniqueidentifier, @owner sysname=SUSER_SNAME(0x01), @rc int;

IF ISNULL(IS_SRVROLEMEMBER('sysadmin'),0)<>1
    THROW 51000,'Run as sysadmin.',1;
IF NOT EXISTS (SELECT 1 FROM sys.databases WHERE name=N'NSRetail' AND state=0 AND is_read_only=0)
    THROW 51000,'NSRetail must be online and writable.',1;
IF OBJECT_ID(N'NSRetail.dbo.USP_P_CALCULATEAVGCP',N'P') IS NULL
    OR OBJECT_ID(N'NSRetail.dbo.AVGCOSTPRICE',N'U') IS NULL
    THROW 51000,'Missing NSRetail average cost procedure or table. Check the warehouse schema.',1;
IF EXISTS (SELECT 1 FROM dbo.sysjobs WHERE name=@name)
    THROW 51000,'Job already installed. No changes made.',1;
IF EXISTS (SELECT 1 FROM dbo.sysjobs j JOIN dbo.sysjobsteps s ON s.job_id=j.job_id
           WHERE j.enabled=1 AND s.subsystem=N'TSQL' AND s.database_name=N'NSRetail'
             AND CHARINDEX(N'USP_P_CALCULATEAVGCP',UPPER(s.command))>0)
    THROW 51000,'An enabled NSRetail job already references USP_P_CALCULATEAVGCP. Review it before adding another schedule.',1;

BEGIN TRY
    BEGIN TRANSACTION;
    EXEC @rc=dbo.sp_add_job @job_name=@name,@owner_login_name=@owner,
        @job_id=@id OUTPUT,@enabled=1,@notify_level_eventlog=2,
        @description=N'Refresh monthly warehouse average costs daily at 22:00 before nightly maintenance.';
    IF @rc<>0 THROW 51000,'Job creation failed.',1;

    EXEC @rc=dbo.sp_add_jobstep @job_id=@id,@step_id=1,
        @step_name=N'Recalculate warehouse average cost prices',
        @subsystem=N'TSQL',@database_name=N'NSRetail',
        @command=N'SET NOCOUNT ON;
DECLARE @result int;
EXEC @result=dbo.USP_P_CALCULATEAVGCP;
IF @result<>0 THROW 51001, ''Average cost calculation returned a failure.'',1;',
        @retry_attempts=2,@retry_interval=5,@on_success_action=1,@on_fail_action=2;
    IF @rc<>0 THROW 51000,'Job step creation failed.',1;

    EXEC @rc=dbo.sp_add_jobschedule @job_id=@id,@name=@name,@enabled=1,
        @freq_type=4,@freq_interval=1,@freq_subday_type=1,@active_start_time=220000;
    IF @rc<>0 THROW 51000,'Daily schedule creation failed.',1;
    EXEC @rc=dbo.sp_add_jobserver @job_id=@id,@server_name=N'(LOCAL)';
    IF @rc<>0 THROW 51000,'Job registration failed.',1;
    COMMIT;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0 ROLLBACK;
    THROW;
END CATCH;
PRINT 'Installed for 22:00 daily. Use AverageCostPrice-02-RunNow.sql for an immediate calculation.';
