USE msdb;
SET NOCOUNT ON;
DECLARE @name sysname=N'NSRetail - Nightly backup and maintenance';
IF NOT EXISTS (SELECT 1 FROM dbo.sysjobs WHERE name=@name)
    THROW 51000,'Install the job first.',1;
-- Agent rejects concurrent starts of the same job. Never start on an intermediate step.
EXEC dbo.sp_start_job @job_name=@name;
PRINT 'Start requested. Refresh the status script until the job finishes.';
