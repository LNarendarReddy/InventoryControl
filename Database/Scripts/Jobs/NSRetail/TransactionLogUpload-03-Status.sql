USE msdb;
SET NOCOUNT ON;
DECLARE @name sysname=N'NSRetail - Transaction Log Upload';
DECLARE @job uniqueidentifier=(SELECT job_id FROM dbo.sysjobs WHERE name=@name);
IF @job IS NULL THROW 51000,'Job missing.',1;
SELECT start_execution_date,stop_execution_date,last_executed_step_id,next_scheduled_run_date
FROM dbo.sysjobactivity WHERE job_id=@job AND session_id=(SELECT MAX(session_id) FROM dbo.syssessions);
SELECT TOP (30) run_date,run_time,run_duration,step_name,run_status,message
FROM dbo.sysjobhistory WHERE job_id=@job ORDER BY instance_id DESC;
-- Run BackupUploadAPI.exe ProdLogStatus on the server for the live pending list.
