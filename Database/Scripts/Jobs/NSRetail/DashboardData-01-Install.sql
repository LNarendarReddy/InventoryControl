-- Install once as sysadmin, after Migrations\20261228_Dashboard.sql. The first scheduled run is at 05:00 server time.
-- 05:00 is after the average cost job (22:00) and the nightly maintenance and backup (23:00).
-- The procedure chooses its own dates. The first run fills the financial year, later runs the previous and current month.
USE msdb;
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @name sysname=N'NSRetail - Dashboard Data',
        @id uniqueidentifier, @owner sysname=SUSER_SNAME(0x01), @rc int;

IF ISNULL(IS_SRVROLEMEMBER('sysadmin'),0)<>1
    THROW 51000,'Run as sysadmin.',1;
IF NOT EXISTS (SELECT 1 FROM sys.databases WHERE name=N'NSRetail' AND state=0 AND is_read_only=0)
    THROW 51000,'NSRetail must be online and writable.',1;
IF OBJECT_ID(N'NSRetail.dbo.USP_P_DASHBOARDDATA',N'P') IS NULL
    OR OBJECT_ID(N'NSRetail.dbo.DASHBOARDSUMMARY',N'U') IS NULL
    THROW 51000,'Missing dashboard procedure or table. Run Migrations\20261228_Dashboard.sql first.',1;
IF EXISTS (SELECT 1 FROM dbo.sysjobs WHERE name=@name)
    THROW 51000,'Job already installed. No changes made.',1;

BEGIN TRY
    BEGIN TRANSACTION;
    EXEC @rc=dbo.sp_add_job @job_name=@name,@owner_login_name=@owner,
        @job_id=@id OUTPUT,@enabled=1,@notify_level_eventlog=2,
        @description=N'Store the dashboard figures till yesterday, daily at 05:00.';
    IF @rc<>0 THROW 51000,'Job creation failed.',1;

    EXEC @rc=dbo.sp_add_jobstep @job_id=@id,@step_id=1,
        @step_name=N'Fill dashboard data till yesterday',
        @subsystem=N'TSQL',@database_name=N'NSRetail',
        @command=N'SET NOCOUNT ON;
DECLARE @result int;
EXEC @result=dbo.USP_P_DASHBOARDDATA;
IF @result<>0 THROW 51001, ''Dashboard data returned a failure.'',1;',
        @retry_attempts=2,@retry_interval=5,@on_success_action=1,@on_fail_action=2;
    IF @rc<>0 THROW 51000,'Job step creation failed.',1;

    EXEC @rc=dbo.sp_add_jobschedule @job_id=@id,@name=@name,@enabled=1,
        @freq_type=4,@freq_interval=1,@freq_subday_type=1,@active_start_time=050000;
    IF @rc<>0 THROW 51000,'Daily schedule creation failed.',1;
    EXEC @rc=dbo.sp_add_jobserver @job_id=@id,@server_name=N'(LOCAL)';
    IF @rc<>0 THROW 51000,'Job registration failed.',1;
    COMMIT;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0 ROLLBACK;
    THROW;
END CATCH;
PRINT 'Installed for 05:00 daily. Use DashboardData-02-RunNow.sql to fill the dashboard now.';
