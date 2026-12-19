USE msdb;
SET NOCOUNT ON;
DECLARE @name sysname=N'NSRetail - Transaction Log Backup';
EXEC dbo.sp_start_job @job_name=@name;
