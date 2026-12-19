-- Read-only. The live receipt queue is also available via BackupUploadAPI.exe ProdLogStatus.
USE msdb;
SET NOCOUNT ON;
DECLARE @jobs TABLE (id uniqueidentifier PRIMARY KEY,name sysname);
INSERT @jobs SELECT job_id,name FROM dbo.sysjobs WHERE name IN (
 N'NSRetail - Nightly backup and maintenance',N'NSRetail - Transaction Log Backup',
 N'NSRetail - Transaction Log Upload');
SELECT j.name,a.start_execution_date,a.stop_execution_date,a.next_scheduled_run_date,
       h.run_date AS last_result_date,h.run_time AS last_result_start,
       CASE h.run_status WHEN 1 THEN 'Succeeded' WHEN 0 THEN 'Failed' WHEN 3 THEN 'Canceled' END last_result
FROM @jobs j
LEFT JOIN dbo.sysjobactivity a ON a.job_id=j.id AND a.session_id=(SELECT MAX(session_id) FROM dbo.syssessions)
OUTER APPLY (SELECT TOP(1) run_status,run_date,run_time FROM dbo.sysjobhistory
    WHERE job_id=j.id AND step_id=0 ORDER BY instance_id DESC) h;
SELECT j.name,s.step_name,h.run_date AS latest_success_date,h.run_time AS latest_success_start,h.run_duration
FROM @jobs j JOIN dbo.sysjobsteps s ON s.job_id=j.id AND s.subsystem=N'CmdExec'
OUTER APPLY (SELECT TOP(1) run_date,run_time,run_duration FROM dbo.sysjobhistory
    WHERE job_id=j.id AND step_id=s.step_id AND run_status=1 ORDER BY instance_id DESC) h;
SELECT TOP (25) j.name,h.run_date,h.run_time,h.step_name,h.run_status,h.message
FROM @jobs j JOIN dbo.sysjobhistory h ON h.job_id=j.id
WHERE h.run_status IN (0,3,4) ORDER BY h.instance_id DESC;
SELECT b.type,b.backup_finish_date,b.has_backup_checksums,b.is_damaged,
       b.compressed_backup_size/1048576.0 AS compressed_MB,m.physical_device_name
FROM (SELECT type,MAX(backup_set_id) id FROM dbo.backupset
    WHERE database_name=N'NSRetail' AND type IN ('D','L') AND is_copy_only=0 GROUP BY type) latest
JOIN dbo.backupset b ON b.backup_set_id=latest.id
JOIN dbo.backupmediafamily m ON m.media_set_id=b.media_set_id;
USE [NSRetail];
SELECT d.recovery_model_desc,d.log_reuse_wait_desc,l.total_log_size_in_bytes/1048576.0 AS log_MB,
    l.used_log_space_in_percent FROM sys.dm_db_log_space_usage l
JOIN sys.databases d ON d.database_id=l.database_id;
SELECT f.physical_name,f.type_desc,f.size/128.0 AS allocated_MB,
    CASE WHEN f.type=0 THEN FILEPROPERTY(f.name,'SpaceUsed')/128.0 END AS data_used_MB,
    v.available_bytes/1073741824.0 AS volume_free_GB
FROM sys.database_files f CROSS APPLY sys.dm_os_volume_stats(DB_ID(),f.file_id) v;
