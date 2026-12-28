# NSRetail backup jobs

## One-click fresh installation

1. Install SQL Server with Agent and restore the writable NSRetail warehouse database, including dbo.USP_P_CALCULATEAVGCP and dbo.AVGCOSTPRICE. Use a local D: drive and an administrator whose Windows login is SQL sysadmin.
2. Copy this entire NSRetail jobs directory to a trusted local folder on the SQL server. Double-click Setup-NSRetail.cmd and approve elevation. Press Enter for the default instance or enter COMPUTER\INSTANCE. The script uses local shared memory and Windows authentication.
3. Setup starts SQL Server Agent if needed and sets it to Automatic. It creates D:\Upload, D:\DailyBackups and D:\DailyBackups\Logs and grants the local SQL service SIDs access. New directories have administrator and SYSTEM control. Existing ACLs are preserved, so check for explicit denies, protected files or untrusted write access on reused folders.
4. Setup installs missing jobs together and skips existing job names, including disabled jobs. It does not upgrade existing jobs or launch RunNow scripts. New jobs are enabled immediately. Average cost runs at 22:00, nightly maintenance at 23:00 and the two log jobs follow the schedules below. A failed SQL installation rolls back new jobs. Folder and service changes remain for a retry.
5. Immediately deploy the API executable, dependencies and configured BackupUploadAPI.exe.config into D:\Upload as administrator. Use the local ProdSqlServer printed by setup. Preserve existing UploadHistory when migrating. The API creates it on first use. No separate permission repair is needed on a fresh server.
6. Confirm FULL recovery and an initial full backup before the first log job. If needed, use FullBackupAndMaintenance-02-RunNow.sql after deploying the API during a maintenance window. Check BackupSummary-Status.sql and AverageCostPrice-03-Status.sql after the jobs run.

## Existing warehouse server with missing morning uploads

1. While the uploader is idle, replace BackupUploadAPI.exe in D:\Upload. Preserve the deployed configuration and UploadHistory.
2. Run Repair-LogPermissions.ps1 in elevated Windows PowerShell on the warehouse server. It grants the default Agent service Modify on D:\DailyBackups\Logs and inheriting children. Investigate any warnings or explicit deny rules.
3. Run TransactionLogBackup-01-Install.sql in SSMS as sysadmin with SQLCMD Mode off between log backups. It updates the existing filename expression in place and preserves the schedule and job history. Future times use six digits.
4. Run TransactionLogUpload-02-RunNow.sql and check TransactionLogUpload-03-Status.sql. The uploader retries managed five-digit morning files using their original names. Keep the files and msdb history intact. Unexpected managed names fail the job and block cleanup.
5. Refresh Backup Status in the updated Warehouse application. It flags missing Warehouse intervals from 08:00 through 20:00 after a 15-minute allowance since the latest full backup. Check nightly step 9 after the next normal run. Cleanup checks both copies and removes each covered local log before its Dropbox revision. A local deletion failure preserves that Dropbox file.

## Manual alternative for the backup jobs

Use the SQL Server machine, a Windows sysadmin connection in SSMS and SQLCMD Mode off. Run outside active job executions. Keep a copy of the deployed binaries, configuration and original Agent job script. This package contains the application's existing Dropbox integration. Keep it private.

1. Restore NSRetail and confirm it is online and writable. The nightly installer creates the complete job in one pass. An existing installation needs no action.
2. Create D:\DailyBackups and D:\DailyBackups\Logs once. SQL Server (NT SERVICE\MSSQLSERVER on this server) needs write and read access. Agent (NT SERVICE\SQLSERVERAGENT) needs read access to D:\DailyBackups, Modify on Logs including subfolders and files, and read and execute on D:\Upload. Grant only administrators write access to executable and configuration files.
3. With the old uploader idle, deploy the package's Upload executable and DLLs to D:\Upload. Merge the supplied .exe.config with the deployed settings. Preserve your existing ProdTarget and other application profiles. Confirm ProdSource is D:\DailyBackups, ProdLogSource is D:\DailyBackups\Logs and ProdSqlServer is the same local instance (default .). Confirm ProdTarget is /NSRetail/Backups/Database_BackUps/Warehouse. Full backups go directly there. The first pending log upload creates only the Logs subfolder under Warehouse. Remove any old ProdLogTarget setting. It is ignored. The app needs permission to create that subfolder, read metadata, upload and delete files there and read metadata and upload to the full backup target. Agent uses integrated SQL authentication for msdb backup history and RESTORE HEADERONLY / VERIFYONLY. Keep the default sysadmin job owner and Agent account on this installation. No application login changes are needed.
4. Run FullBackupAndMaintenance-01-Install.sql once. It schedules the entire nightly job at 23:00 server time, including managed log cleanup. To run immediately, use FullBackupAndMaintenance-02-RunNow.sql outside business hours. Check FullBackupAndMaintenance-03-Status.sql. Ensure FULL recovery and a verified full backup before starting the daytime jobs.
5. Run TransactionLogBackup-01-Install.sql. Run TransactionLogBackup-02-RunNow.sql once and check TransactionLogBackup-03-Status.sql for a successful job and verified .trn. The first file can be large. The installer enables the schedule immediately. If a scheduled run has already started, let it finish.
6. Run TransactionLogUpload-01-Install.sql, then TransactionLogUpload-02-RunNow.sql. Check TransactionLogUpload-03-Status.sql and confirm the file in Dropbox. Run D:\Upload\BackupUploadAPI.exe ProdLogStatus from the server for the tracked queue. The status command uses the Windows account running it. Keep UploadHistory between deployments.
7. Use BackupSummary-Status.sql to review all three jobs. Always start the nightly job from its configured first step.

## Schedule and recovery limits

- Every 15 minutes from 08:00 through 20:00 inclusive, local server time. The 49 log backups use compression and checksums. SQL verifies each file. The uploader also checks the exact backup set and verifies it independently before transfer.
- Uploads run every 15 minutes from 08:05 through 22:50. Three immediate retries on transient failures use a 30-second delay. A failed file remains pending and the next run resumes in sequence. Immediate retries are for transaction logs. The nightly full upload reports failure if it cannot confirm the remote file.
- The 23:00 nightly job starts at step 4. Its normal order is 4, 5, 6, 1, 2, 3, 7, 9. Maintenance errors route to a fallback full backup, verification and upload attempt followed by a failed job result without cleanup. Agent job history and Windows Application log record failures. No email operator is configured.
- No automatic shrink or full backup deletion. Between 20:00 and 08:00 the 15-minute recovery target does not apply. A full backup does not truncate the transaction log. Allow sufficient log drive space for overnight maintenance and a larger first morning backup.
- The uploader tracks only this job's named log backups in msdb on the current database and recovery fork. Keep msdb history and the JSON receipts. The queue reads the local SQL instance and expects matching local paths. It cannot reconstruct missing history by scanning arbitrary files.
- Cleanup requires the active nightly job's seven successful steps, verified full backup, matching Dropbox size and content hash, and uploaded receipts for covered logs. It checks backup finish time, last LSN, database and fork. Later, manual, unrelated and full backup files remain. A pending log blocks cleanup. Changed files or remote revisions stop deletion. Deletion proceeds file by file and can resume on a later successful night. If a problem occurs, review both destinations and the history before retrying.
- Removing both copies of a log removes the ability to restore through that log to earlier points in the day. Keep an independent copy if longer point-in-time retention is required. VERIFYONLY does not replace a test restore. Periodically restore a downloaded full backup and subsequent logs to a separate database with unique file paths.

## Operational checks

The first ProdLog, ProdLogStatus or ProdLogCleanup invocation automatically creates UploadHistory under ProdLogSource (normally D:\DailyBackups\Logs\UploadHistory). Preserve this subfolder when refreshing the server. Existing installations with D:\Upload\UploadHistory continue to use it and need Agent Modify on that subfolder. If both directories exist the uploader stops to avoid splitting receipts and locks. Keep a single authoritative copy. Recreating an empty directory cannot recover lost upload receipts or SQL backup history.

Use status scripts after each start. Step 0 contains the job result and run_status 4 is captured output. A successful upload job can mean the queue was empty. Verify the first actual Dropbox transfer and check the local receipt. If cleanup is blocked, resolve pending uploads and allow the next successful night to run. Do not invoke ProdLogCleanup manually. To suspend pruning while troubleshooting, disable the nightly cleanup path only after arranging continued verified full backups. Keep regular log backups running while the database remains in FULL recovery.

## Dashboard data job

Fills the dashboard of the web application every day at 05:00, after the average cost, maintenance and backup jobs. Setup-NSRetail does not install it.

1. Run the dashboard section at the end of Database\Scripts\NSRetail_WH.sql on NSRetail, or the supplied 20261228_Dashboard.sql. It adds four tables and five procedures.
2. Run DashboardData-01-Install.sql, then DashboardData-02-RunNow.sql outside business hours. The first run stores every day from 1 April of the financial year. It took about 5 minutes on the local copy.
3. Check DashboardData-03-Status.sql.

Later runs store the previous and current month again till yesterday, because the average cost job recalculates those months. To store other dates again, run EXEC dbo.USP_P_DASHBOARDDATA @FromDate = 'yyyymmdd', @ToDate = 'yyyymmdd'.
