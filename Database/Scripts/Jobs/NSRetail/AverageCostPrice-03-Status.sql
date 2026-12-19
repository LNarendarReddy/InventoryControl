-- Read-only. Job history shows actual runs. AVGCPDATE identifies a month, not a run time.
USE msdb;
SET NOCOUNT ON;
DECLARE @id uniqueidentifier=(SELECT job_id FROM dbo.sysjobs
    WHERE name=N'NSRetail - Average Cost Price Calculation');
IF @id IS NULL THROW 51000,'Average cost job is not installed on this instance.',1;

SELECT j.name,j.enabled AS job_enabled,s.enabled AS schedule_enabled,
       s.active_start_time AS daily_time_HHMMSS,a.next_scheduled_run_date,
       a.start_execution_date,a.stop_execution_date,
       CASE WHEN a.start_execution_date IS NOT NULL AND a.stop_execution_date IS NULL THEN 'Running'
            WHEN a.run_requested_date IS NOT NULL AND a.start_execution_date IS NULL THEN 'Requested'
            ELSE 'Idle' END AS activity
FROM dbo.sysjobs j
LEFT JOIN dbo.sysjobschedules js ON js.job_id=j.job_id
LEFT JOIN dbo.sysschedules s ON s.schedule_id=js.schedule_id
LEFT JOIN dbo.sysjobactivity a ON a.job_id=j.job_id
    AND a.session_id=(SELECT MAX(session_id) FROM dbo.syssessions)
WHERE j.job_id=@id;

-- Step 0 is the overall outcome, step 1 includes any retry messages.
SELECT TOP (30) run_date,run_time,run_duration AS duration_HHMMSS,step_id,step_name,
       CASE run_status WHEN 0 THEN 'Failed' WHEN 1 THEN 'Succeeded' WHEN 2 THEN 'Retry'
            WHEN 3 THEN 'Canceled' WHEN 4 THEN 'In progress' END AS result,message
FROM dbo.sysjobhistory WHERE job_id=@id ORDER BY instance_id DESC;

DECLARE @month date=DATEFROMPARTS(YEAR(GETDATE()),MONTH(GETDATE()),1);
SELECT m.month_start,COUNT_BIG(a.AVGCPDATE) AS average_cost_rows
FROM (VALUES (@month),(DATEADD(month,-1,@month))) m(month_start)
LEFT JOIN NSRetail.dbo.AVGCOSTPRICE a ON a.AVGCPDATE=m.month_start
GROUP BY m.month_start ORDER BY m.month_start DESC;
