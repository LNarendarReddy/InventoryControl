-- Starts the dashboard data job asynchronously. The regular daily schedule stays enabled.
USE msdb;
SET NOCOUNT ON;
DECLARE @name sysname=N'NSRetail - Dashboard Data', @rc int;
IF NOT EXISTS (SELECT 1 FROM dbo.sysjobs WHERE name=@name)
    THROW 51000,'Run DashboardData-01-Install.sql first.',1;
EXEC @rc=dbo.sp_start_job @job_name=@name;
IF @rc<>0 THROW 51000,'SQL Server Agent could not start the dashboard data job.',1;
PRINT 'Start requested. Refresh DashboardData-03-Status.sql to confirm completion.';
