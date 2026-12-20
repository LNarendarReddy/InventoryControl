-- SSMS with SQLCMD mode off. For an installed job, only normalize the filename.
USE msdb;
SET NOCOUNT ON;
DECLARE @name sysname=N'NSRetail - Transaction Log Backup';
SET XACT_ABORT ON;
IF ISNULL(IS_SRVROLEMEMBER('sysadmin'),0)<>1 THROW 51000,'Run as sysadmin.',1;
IF DB_ID(N'NSRetail') IS NULL THROW 51000,'Missing database.',1;
DECLARE @id uniqueidentifier,@owner sysname=SUSER_SNAME(0x01),@rc int;
DECLARE @filename nvarchar(512)=N'DECLARE @file nvarchar(512)=N''D:\DailyBackups\Logs\NSRetail_LOG_$(ESCAPE_NONE(STRTDT))_'' + RIGHT(''000000'' + ''$(ESCAPE_NONE(STRTTM))'',6) + ''.trn'';';
SELECT @id=job_id FROM dbo.sysjobs WHERE name=@name;
IF @id IS NOT NULL
BEGIN
    DECLARE @old nvarchar(512)=N'DECLARE @file nvarchar(512)=N''D:\DailyBackups\Logs\NSRetail_LOG_$(ESCAPE_NONE(STRTDT))_$(ESCAPE_NONE(STRTTM)).trn'';',
            @existing nvarchar(max);
    SELECT @existing=command FROM dbo.sysjobsteps
    WHERE job_id=@id AND step_id=1 AND subsystem=N'TSQL'
      AND step_name=N'Back up and verify transaction log';
    IF CHARINDEX(@filename,@existing)>0
    BEGIN
        PRINT 'The installed job already uses six-digit log backup times.';
        RETURN;
    END;
    IF @existing IS NULL OR CHARINDEX(@old,@existing)=0
        THROW 51000,'Unexpected backup step or path. No changes made.',1;
    SET @existing=REPLACE(@existing,@old,@filename);
    EXEC @rc=dbo.sp_update_jobstep @job_id=@id,@step_id=1,@command=@existing;
    IF @rc<>0 THROW 51000,'Unable to update the log filename.',1;
    PRINT 'Updated the log filename. Schedule and job history preserved.';
    RETURN;
END;
DECLARE @command nvarchar(max)=N'SET NOCOUNT ON;
IF (SELECT recovery_model_desc FROM sys.databases WHERE name=N''NSRetail'') <> ''FULL''
    THROW 51001, ''Requires FULL recovery and an initial full backup.'',1;
'+@filename+N'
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
