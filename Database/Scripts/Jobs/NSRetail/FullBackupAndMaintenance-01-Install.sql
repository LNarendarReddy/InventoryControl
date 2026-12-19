-- Fresh install of the complete 23:00 job. Run once in SSMS as sysadmin with SQLCMD mode off.
-- Deploy BackupUploadAPI first. The two daytime transaction log jobs have separate installers.
-- CHECKDB, index and statistics maintenance precede backup, verification, upload and reporting.
-- Cleanup requires a successful run and removes only covered managed log backups locally and on Dropbox.
-- Only the backup step changes recovery. FULL needs regular log backups.
-- The backup folder must already exist and match ProdSource. Use a dedicated folder.
-- SQL Server needs write/read access. Agent needs read/execute access and Dropbox connectivity.
USE msdb;
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @folder nvarchar(240)=N'D:\DailyBackups',
        @exe nvarchar(500)=N'D:\Upload\BackupUploadAPI.exe',
        @job sysname=N'NSRetail - Nightly backup and maintenance',
        @owner sysname=SUSER_SNAME(0x01),
        @id uniqueidentifier, @rc int, @cmd nvarchar(max);
IF ISNULL(IS_SRVROLEMEMBER('sysadmin'),0)<>1 THROW 51000,'Run as a sysadmin.',1;
IF NOT EXISTS (SELECT 1 FROM sys.databases WHERE name=N'NSRetail' AND state=0 AND is_read_only=0)
    THROW 51000,'Expected writable database NSRetail is not online.',1;
IF EXISTS (SELECT 1 FROM dbo.sysjobs WHERE name=@job)
    THROW 51000,'Job already exists. No changes made. Use the run script to start it.',1;
IF NOT EXISTS (SELECT 1 FROM sys.dm_os_file_exists(@folder) WHERE file_is_a_directory=1)
    THROW 51000,'Check backup folder and SQL Server service access.',1;
IF RIGHT(@folder,1)=N'\' SET @folder=LEFT(@folder,LEN(@folder)-1);
IF CHARINDEX(N'''',@folder+@exe)>0 OR CHARINDEX(N'"',@folder+@exe)>0
    THROW 51000,'Use paths without quote characters.',1;
DECLARE @filename nvarchar(128)=N'NSRetail_FULL_$(ESCAPE_NONE(STRTDT))_$(ESCAPE_NONE(STRTTM)).bak';
DECLARE @file nvarchar(500)=@folder+N'\'+@filename;
BEGIN TRY
    BEGIN TRANSACTION;
    EXEC @rc=dbo.sp_add_job @job_name=@job,@owner_login_name=@owner,
        @enabled=1,@notify_level_eventlog=2,@job_id=@id OUTPUT,
        @description=N'Integrity and index work, full backup, verification, confirmed Dropbox upload, space report and covered log cleanup.';
    IF @rc<>0 THROW 51000,'Job creation failed.',1;

    -- 1. Set FULL recovery and back up NSRetail
    SET @cmd=N'IF (SELECT recovery_model_desc FROM sys.databases WHERE name=N''NSRetail'') <> ''FULL''
    ALTER DATABASE [NSRetail] SET RECOVERY FULL;
DECLARE @file nvarchar(4000) = N''{file}'';
IF EXISTS (SELECT 1 FROM sys.dm_os_file_exists(@file) WHERE file_exists=1)
    THROW 51001, ''Backup file already exists. Start a new run.'', 1;
BACKUP DATABASE [NSRetail] TO DISK = @file
    WITH COMPRESSION, CHECKSUM, STOP_ON_ERROR, STATS=10;
PRINT @file;';
    SET @cmd=REPLACE(@cmd,N'{file}',@file);
    EXEC @rc=dbo.sp_add_jobstep @job_id=@id,@step_id=1,
        @step_name=N'Set FULL recovery and back up NSRetail',@subsystem=N'TSQL',@database_name=N'master',
        @command=@cmd,@flags=4,@on_success_action=3,
        @on_fail_action=2;
    IF @rc<>0 THROW 51000,'Step 1 creation failed.',1;

    -- 2. Verify full backup with checksums
    SET @cmd=N'DECLARE @file nvarchar(4000) = N''{file}'';
RESTORE VERIFYONLY FROM DISK = @file WITH CHECKSUM, STOP_ON_ERROR;
PRINT @file;';
    SET @cmd=REPLACE(@cmd,N'{file}',@file);
    EXEC @rc=dbo.sp_add_jobstep @job_id=@id,@step_id=2,
        @step_name=N'Verify full backup with checksums',@subsystem=N'TSQL',@database_name=N'master',
        @command=@cmd,@flags=4,@on_success_action=3,
        @on_fail_action=2;
    IF @rc<>0 THROW 51000,'Step 2 creation failed.',1;

    -- 3. Upload verified file to Dropbox
    SET @cmd=N'"'+@exe+N'" Prod '+@filename;
    EXEC @rc=dbo.sp_add_jobstep @job_id=@id,@step_id=3,
        @step_name=N'Upload verified file to Dropbox',@subsystem=N'CmdExec',
        @command=@cmd,@flags=32,@on_success_action=3,
        @on_fail_action=2;
    IF @rc<>0 THROW 51000,'Step 3 creation failed.',1;

    -- 4. Full integrity check
    SET @cmd=N'DBCC CHECKDB (N''NSRetail'') WITH NO_INFOMSGS, ALL_ERRORMSGS;';
    EXEC @rc=dbo.sp_add_jobstep @job_id=@id,@step_id=4,
        @step_name=N'Full integrity check',@subsystem=N'TSQL',@database_name=N'NSRetail',
        @command=@cmd,@flags=4,@on_success_action=3,
        @on_fail_action=2;
    IF @rc<>0 THROW 51000,'Step 4 creation failed.',1;

    -- 5. Selective rowstore index maintenance
    SET @cmd=N'SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
SET LOCK_TIMEOUT 30000;
DECLARE @cmd nvarchar(max), @count int=0;
DECLARE todo CURSOR LOCAL FAST_FORWARD FOR
SELECT N''ALTER INDEX ''+QUOTENAME(i.name)+N'' ON ''+QUOTENAME(s.name)+N''.''+QUOTENAME(t.name)
     + CASE WHEN p.avg_fragmentation_in_percent >= 30 THEN N'' REBUILD''
            ELSE N'' REORGANIZE'' END
FROM sys.dm_db_index_physical_stats(DB_ID(),NULL,NULL,NULL,''LIMITED'') p
JOIN sys.tables t ON t.object_id=p.object_id
JOIN sys.schemas s ON s.schema_id=t.schema_id
JOIN sys.indexes i ON i.object_id=p.object_id AND i.index_id=p.index_id
JOIN sys.filegroups f ON f.data_space_id=i.data_space_id
WHERE t.is_ms_shipped=0 AND t.is_memory_optimized=0 AND f.is_read_only=0
  AND i.type IN (1,2) AND i.is_disabled=0 AND i.is_hypothetical=0
  AND p.index_level=0 AND p.alloc_unit_type_desc=''IN_ROW_DATA''
  AND p.page_count>=1000 AND p.avg_fragmentation_in_percent>=10
  AND (i.allow_page_locks=1 OR p.avg_fragmentation_in_percent>=30)
ORDER BY p.page_count;
OPEN todo;
FETCH NEXT FROM todo INTO @cmd;
WHILE @@FETCH_STATUS=0
BEGIN
    PRINT @cmd;
    EXEC sys.sp_executesql @cmd;
    SET @count+=1;
    FETCH NEXT FROM todo INTO @cmd;
END;
CLOSE todo;
DEALLOCATE todo;
PRINT CONCAT(''Indexes maintained: '',@count);';
    EXEC @rc=dbo.sp_add_jobstep @job_id=@id,@step_id=5,
        @step_name=N'Selective rowstore index maintenance',@subsystem=N'TSQL',@database_name=N'NSRetail',
        @command=@cmd,@flags=4,@on_success_action=3,
        @on_fail_action=2;
    IF @rc<>0 THROW 51000,'Step 5 creation failed.',1;

    -- 6. Refresh changed statistics
    SET @cmd=N'DECLARE @rc int;
EXEC @rc=sys.sp_updatestats;
IF @rc<>0 THROW 51002, ''Statistics update failed.'', 1;';
    EXEC @rc=dbo.sp_add_jobstep @job_id=@id,@step_id=6,
        @step_name=N'Refresh changed statistics',@subsystem=N'TSQL',@database_name=N'NSRetail',
        @command=@cmd,@flags=4,@on_success_action=3,
        @on_fail_action=2;
    IF @rc<>0 THROW 51000,'Step 6 creation failed.',1;

    -- 7. Report data and log usage
    SET @cmd=N'DECLARE @msg nvarchar(2048);
SELECT @msg=CONCAT(''NSRetail log allocated MB='',total_log_size_in_bytes/1048576,
    '', used MB='',used_log_space_in_bytes/1048576,
    '', used %='',CONVERT(decimal(6,2),used_log_space_in_percent),
    '', reuse wait='',d.log_reuse_wait_desc,
    '', data allocated MB='',(SELECT SUM(CONVERT(bigint,size))/128 FROM sys.database_files WHERE type=0),
    '', data used MB='',(SELECT SUM(CONVERT(bigint,FILEPROPERTY(name,''SpaceUsed'')))/128 FROM sys.database_files WHERE type=0))
FROM sys.dm_db_log_space_usage CROSS JOIN sys.databases d WHERE d.database_id=DB_ID();
PRINT @msg;';
    EXEC @rc=dbo.sp_add_jobstep @job_id=@id,@step_id=7,
        @step_name=N'Report data and log usage',@subsystem=N'TSQL',@database_name=N'NSRetail',
        @command=@cmd,@flags=4,@on_success_action=1,
        @on_fail_action=2;
    IF @rc<>0 THROW 51000,'Step 7 creation failed.',1;

    -- 8. Report space after failure and fail job
    SET @cmd=N'DECLARE @msg nvarchar(2048);
SELECT @msg=CONCAT(''NSRetail log allocated MB='',total_log_size_in_bytes/1048576,
    '', used MB='',used_log_space_in_bytes/1048576,
    '', used %='',CONVERT(decimal(6,2),used_log_space_in_percent),
    '', reuse wait='',d.log_reuse_wait_desc,
    '', data allocated MB='',(SELECT SUM(CONVERT(bigint,size))/128 FROM sys.database_files WHERE type=0),
    '', data used MB='',(SELECT SUM(CONVERT(bigint,FILEPROPERTY(name,''SpaceUsed'')))/128 FROM sys.database_files WHERE type=0))
FROM sys.dm_db_log_space_usage CROSS JOIN sys.databases d WHERE d.database_id=DB_ID();
PRINT @msg;';
    EXEC @rc=dbo.sp_add_jobstep @job_id=@id,@step_id=8,
        @step_name=N'Report space after failure and fail job',@subsystem=N'TSQL',@database_name=N'NSRetail',
        @command=@cmd,@flags=4,@on_success_action=2,
        @on_fail_action=2;
    IF @rc<>0 THROW 51000,'Step 8 creation failed.',1;

    -- The uploader checks successful steps 1 through 7 before allowing cleanup.
    -- Normal route 4 -> 5 -> 6 -> 1 -> 2 -> 3 -> 7 -> 9.
    -- Maintenance failures use 10 -> 11 -> 12 -> 8 and never reach cleanup.
    SET @cmd=N'"'+@exe+N'" ProdLogCleanup '+@filename;
    EXEC @rc=dbo.sp_add_jobstep @job_id=@id,@step_id=9,@step_name=N'Clean covered transaction logs',
        @subsystem=N'CmdExec',@command=@cmd,@flags=32,@on_success_action=1,@on_fail_action=2;
    IF @rc<>0 THROW 51000,'Cleanup step creation failed.',1;
    DECLARE @copy int=1,@target int,@title sysname,@system nvarchar(40),@db sysname,@flags int;
    WHILE @copy<=3
    BEGIN
        SET @target=@copy+9;
        SELECT @cmd=command,@title=N'After maintenance failure - '+step_name,
            @system=subsystem,@db=database_name,@flags=flags
        FROM dbo.sysjobsteps WHERE job_id=@id AND step_id=@copy;
        EXEC @rc=dbo.sp_add_jobstep @job_id=@id,@step_id=@target,@step_name=@title,
            @subsystem=@system,@database_name=@db,@command=@cmd,@flags=@flags,
            @on_success_action=4,@on_success_step_id=8,@on_fail_action=4,@on_fail_step_id=8;
        IF @rc<>0 THROW 51000,'Fallback creation failed.',1;
        SET @copy+=1;
    END;
    DECLARE @routes TABLE (step_id int PRIMARY KEY,success_id int,failure_id int);
    INSERT @routes VALUES (1,2,8),(2,3,8),(3,7,8),(4,5,10),(5,6,10),(6,1,10),(7,9,8),(10,11,8),(11,12,8);
    DECLARE @route int,@success int,@failure int;
    WHILE EXISTS(SELECT 1 FROM @routes)
    BEGIN
        SELECT TOP(1) @route=step_id,@success=success_id,@failure=failure_id FROM @routes ORDER BY step_id;
        EXEC @rc=dbo.sp_update_jobstep @job_id=@id,@step_id=@route,@on_success_action=4,
            @on_success_step_id=@success,@on_fail_action=4,@on_fail_step_id=@failure;
        IF @rc<>0 THROW 51000,'Routing update failed.',1;
        DELETE FROM @routes WHERE step_id=@route;
    END;
    EXEC @rc=dbo.sp_update_job @job_id=@id,@start_step_id=4;
    IF @rc<>0 THROW 51000,'Job update failed.',1;
    EXEC @rc=dbo.sp_add_jobschedule @job_id=@id,@name=@job,@enabled=1,
        @freq_type=4,@freq_interval=1,@active_start_time=230000;
    IF @rc<>0 THROW 51000,'Schedule creation failed.',1;
    EXEC @rc=dbo.sp_add_jobserver @job_id=@id,@server_name=N'(LOCAL)';
    IF @rc<>0 THROW 51000,'Local job registration failed.',1;
    COMMIT;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0 ROLLBACK;
    THROW;
END CATCH;
PRINT 'Installed. Use the run script for an immediate run. Daily schedule is 23:00 server time.';
