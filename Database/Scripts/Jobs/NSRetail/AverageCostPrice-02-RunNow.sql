-- Starts the calculation asynchronously. The regular daily schedule stays enabled.
USE msdb;
SET NOCOUNT ON;
DECLARE @name sysname=N'NSRetail - Average Cost Price Calculation', @rc int;
IF NOT EXISTS (SELECT 1 FROM dbo.sysjobs WHERE name=@name)
    THROW 51000,'Run AverageCostPrice-01-Install.sql first.',1;
EXEC @rc=dbo.sp_start_job @job_name=@name;
IF @rc<>0 THROW 51000,'SQL Server Agent could not start the calculation.',1;
PRINT 'Start requested. Refresh AverageCostPrice-03-Status.sql to confirm completion.';
