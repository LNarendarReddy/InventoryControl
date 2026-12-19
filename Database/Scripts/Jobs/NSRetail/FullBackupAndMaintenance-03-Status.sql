USE msdb;
SET NOCOUNT ON;
DECLARE @job uniqueidentifier=(SELECT job_id FROM dbo.sysjobs WHERE name=N'NSRetail - Nightly backup and maintenance');
IF @job IS NULL THROW 51000,'Job not installed on this instance.',1;
SELECT start_execution_date,stop_execution_date,last_executed_step_id,next_scheduled_run_date,
    CASE WHEN start_execution_date IS NOT NULL AND stop_execution_date IS NULL THEN 'Running'
         ELSE 'Idle' END AS activity
FROM dbo.sysjobactivity WHERE job_id=@job AND session_id=(SELECT MAX(session_id) FROM dbo.syssessions);
-- Step 0 is the final job result. Check timestamps so you do not mistake a previous run for this one.
SELECT TOP (35) run_date,run_time,step_id,step_name,
    CASE run_status WHEN 0 THEN 'Failed' WHEN 1 THEN 'Succeeded' WHEN 2 THEN 'Retry'
         WHEN 3 THEN 'Canceled' WHEN 4 THEN 'Output' END AS result,message
FROM dbo.sysjobhistory WHERE job_id=@job ORDER BY instance_id DESC;
SELECT TOP (5) b.backup_finish_date,b.has_backup_checksums,b.is_damaged,
    b.compressed_backup_size/1048576.0 AS compressed_MB,m.physical_device_name
FROM dbo.backupset b JOIN dbo.backupmediafamily m ON m.media_set_id=b.media_set_id
WHERE b.database_name=N'NSRetail' AND b.type='D' ORDER BY b.backup_finish_date DESC;
USE [NSRetail];
SELECT d.recovery_model_desc,d.log_reuse_wait_desc,l.total_log_size_in_bytes/1048576.0 AS log_MB,
    l.used_log_space_in_percent,v.available_bytes/1073741824.0 AS volume_free_GB,f.physical_name
FROM sys.dm_db_log_space_usage l CROSS JOIN sys.databases d CROSS JOIN sys.database_files f
CROSS APPLY sys.dm_os_volume_stats(DB_ID(),f.file_id) v
WHERE d.database_id=DB_ID() AND f.type=1;
