USE msdb;
SET NOCOUNT ON;
DECLARE @name sysname=N'NSRetail - Transaction Log Backup';
SET XACT_ABORT ON;
IF ISNULL(IS_SRVROLEMEMBER('sysadmin'),0)<>1 THROW 51000,'Run as sysadmin.',1;
IF DB_ID(N'NSRetail') IS NULL THROW 51000,'Missing database.',1;
IF EXISTS (SELECT 1 FROM dbo.sysjobs WHERE name=@name) THROW 51000,'Already installed.',1;
DECLARE @id uniqueidentifier,@owner sysname=SUSER_SNAME(0x01),@rc int;
DECLARE @command nvarchar(max)=N'SET NOCOUNT ON;
IF (SELECT recovery_model_desc FROM sys.databases WHERE name=N''NSRetail'') <> ''FULL''
    THROW 51001, ''Requires FULL recovery and an initial full backup.'',1;
DECLARE @file nvarchar(512)=N''D:\DailyBackups\Logs\NSRetail_LOG_$(ESCAPE_NONE(STRTDT))_$(ESCAPE_NONE(STRTTM)).trn'';
IF EXISTS (SELECT 1 FROM sys.dm_os_file_exists(@file) WHERE file_exists=1)
    THROW 51002, ''Log filename already exists.'',1;
BACKUP LOG [NSRetail] TO DISK=@file
 WITH NAME=N''NSRetail managed transaction log'', COMPRESSION,CHECKSUM,STOP_ON_ERROR;
RESTORE VERIFYONLY FROM DISK=@file WITH CHECKSUM,STOP_ON_ERROR;
PRINT CONCAT(''Verified '',@file);';
BEGIN TRY
    BEGIN TRANSACTION;
    EXEC @rc=dbo.sp_add_job @job_name=@name,@owner_login_name=@owner,
        @job_id=@id OUTPUT,@enabled=1,@notify_level_eventlog=2;
    IF @rc<>0 THROW 51000,'Job creation failed.',1;
    EXEC @rc=dbo.sp_add_jobstep @job_id=@id,@step_id=1,
        @step_name=N'Back up and verify transaction log',
        @subsystem=N'TSQL',@command=@command,@flags=4,
        @on_success_action=1,@on_fail_action=2;
    IF @rc<>0 THROW 51000,'Job step creation failed.',1;
    EXEC @rc=dbo.sp_add_jobschedule @job_id=@id,@name=@name,
        @freq_type=4,@freq_interval=1,@freq_subday_type=4,@freq_subday_interval=15,
        @active_start_time=080000,@active_end_time=200059;
    IF @rc<>0 THROW 51000,'Schedule creation failed.',1;
    EXEC @rc=dbo.sp_add_jobserver @job_id=@id,@server_name=N'(LOCAL)';
    IF @rc<>0 THROW 51000,'Job registration failed.',1;
    COMMIT;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0 ROLLBACK;
    THROW;
END CATCH;
