USE msdb;
SET NOCOUNT ON;
DECLARE @name sysname=N'NSRetail - Transaction Log Backup';
DECLARE @job uniqueidentifier=(SELECT job_id FROM dbo.sysjobs WHERE name=@name);
IF @job IS NULL THROW 51000,'Job missing.',1;
SELECT start_execution_date,stop_execution_date,last_executed_step_id,next_scheduled_run_date
FROM dbo.sysjobactivity WHERE job_id=@job AND session_id=(SELECT MAX(session_id) FROM dbo.syssessions);
SELECT TOP (30) run_date,run_time,run_duration,step_name,run_status,message
FROM dbo.sysjobhistory WHERE job_id=@job ORDER BY instance_id DESC;
SELECT TOP (49) b.backup_finish_date,b.has_backup_checksums,b.is_damaged,
    b.compressed_backup_size/1048576.0 AS compressed_MB,m.physical_device_name
FROM dbo.backupset b JOIN dbo.backupmediafamily m ON b.media_set_id=m.media_set_id
WHERE b.database_name=N'NSRetail' AND b.type='L' ORDER BY b.backup_set_id DESC;
