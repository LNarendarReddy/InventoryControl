using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace BackupUploadAPI
{
    internal class Backup
    {
        public string Name, Id, Path;
        public Guid Database, Fork;
        public decimal LastLsn;
        public DateTime Started, Finished;

        public bool CoveredBy(Backup full)
        {
            return Database == full.Database && Fork == full.Fork &&
                LastLsn <= full.LastLsn && Finished <= full.Started;
        }
    }

    internal sealed class BackupCatalog : IDisposable
    {
        readonly SqlConnection connection;
        public List<string> UnexpectedLogs { get; } = new List<string>();

        // Older Agent jobs wrote 80000 rather than 080000. Preserve the on-disk name
        // because both msdb and the Dropbox receipt refer to that exact file.
        internal static bool IsManagedLogName(string name)
        {
            var parts = Regex.Match(name, @"^NSRetail_LOG_([0-9]{8})_([0-9]{5,6})\.trn\z");
            DateTime time;
            return parts.Success && DateTime.TryParseExact(
                parts.Groups[1].Value + parts.Groups[2].Value.PadLeft(6, '0'),
                "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out time);
        }

        public BackupCatalog()
        {
            connection = new SqlConnection(new SqlConnectionStringBuilder {
                DataSource = Program.Setting("ProdSqlServer"), InitialCatalog = "msdb",
                IntegratedSecurity = true, ApplicationName = "NSRetail backup verification"
            }.ConnectionString);
            connection.Open();
        }

        // Only accept completed, single-file backups from this database and recovery fork.
        public List<Backup> Read(string mode, string filename = null)
        {
            bool full = mode == "Prod";
            string folder = Path.GetFullPath(Program.Setting(mode + "Source")).TrimEnd('\\') + "\\";
            if (!full) UnexpectedLogs.Clear();
            var backups = new List<Backup>();
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = @"
SELECT m.physical_device_name,b.backup_set_uuid,b.database_guid,b.last_recovery_fork_guid,
       b.last_lsn,b.backup_start_date,b.backup_finish_date
FROM dbo.backupset b
JOIN dbo.backupmediafamily m ON b.media_set_id=m.media_set_id
JOIN dbo.backupmediaset s ON s.media_set_id=b.media_set_id
JOIN master.sys.database_recovery_status d ON d.database_id=DB_ID(N'NSRetail')
 AND d.database_guid=b.database_guid AND d.recovery_fork_guid=b.last_recovery_fork_guid
WHERE b.database_name=N'NSRetail' AND b.type=@type AND b.is_copy_only=0
 AND b.position=1 AND b.is_damaged=0 AND b.has_backup_checksums=1 AND s.media_family_count=1
 AND b.backup_finish_date IS NOT NULL AND m.device_type=2
 AND (@type='D' OR b.name=N'NSRetail managed transaction log')
 AND LEFT(m.physical_device_name,LEN(@folder))=@folder
ORDER BY b.backup_set_id";
                cmd.Parameters.Add("@type", SqlDbType.Char, 1).Value = full ? "D" : "L";
                cmd.Parameters.Add("@folder", SqlDbType.NVarChar, 512).Value = folder;
                using (var reader = cmd.ExecuteReader())
                while (reader.Read())
                {
                    string path = reader.GetString(0), name = Path.GetFileName(path);
                    if ((filename != null && name != filename) ||
                        !string.Equals(path, folder + name, StringComparison.OrdinalIgnoreCase)) continue;
                    if (full && !Regex.IsMatch(name, @"^NSRetail_FULL_[0-9]{8}_[0-9]{6}\.bak\z")) continue;
                    if (!full && !IsManagedLogName(name))
                    {
                        UnexpectedLogs.Add(name);
                        continue;
                    }
                    backups.Add(new Backup { Path = path, Name = name, Id = reader.GetGuid(1).ToString(),
                        Database = reader.GetGuid(2), Fork = reader.GetGuid(3), LastLsn = reader.GetDecimal(4),
                        Started = reader.GetDateTime(5), Finished = reader.GetDateTime(6) });
                }
            }
            return backups;
        }

        // A manual invocation or a restart from the middle of the job must never prune files.
        public void RequireNightlySuccess(Backup full)
        {
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = @"
SELECT COUNT(DISTINCT h.step_id)
FROM dbo.sysjobs j
JOIN dbo.sysjobactivity a ON a.job_id=j.job_id
JOIN dbo.sysjobhistory h ON h.job_id=j.job_id
WHERE j.name=N'NSRetail - Nightly backup and maintenance'
 AND a.session_id=(SELECT MAX(session_id) FROM dbo.syssessions)
 AND a.start_execution_date IS NOT NULL AND a.stop_execution_date IS NULL
 AND @file=N'NSRetail_FULL_'+CONVERT(char(8),a.start_execution_date,112)+N'_'
             +REPLACE(CONVERT(char(8),a.start_execution_date,108),':','')+N'.bak'
 AND h.instance_id>ISNULL((SELECT MAX(p.instance_id) FROM dbo.sysjobhistory p
     WHERE p.job_id=j.job_id AND (p.step_id=0 OR p.run_status IN (0,3))),0)
 AND h.run_status=1 AND h.step_id BETWEEN 1 AND 7
 AND dbo.agent_datetime(h.run_date,h.run_time)>=a.start_execution_date";
                cmd.Parameters.Add("@file", SqlDbType.NVarChar, 256).Value = full.Name;
                if ((int)cmd.ExecuteScalar() != 7)
                    throw new InvalidOperationException("Cleanup requires all seven successful steps in this active nightly run.");
            }
        }

        public void Verify(Backup backup)
        {
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandTimeout = 0;
                cmd.Parameters.Add("@path", SqlDbType.NVarChar, 512).Value = backup.Path;
                cmd.CommandText = "RESTORE HEADERONLY FROM DISK=@path";
                using (var reader = cmd.ExecuteReader())
                {
                    if (!reader.Read() || reader["BackupSetGUID"].ToString() != backup.Id || reader.Read())
                        throw new InvalidDataException("Unexpected backup set in " + backup.Name);
                }
                cmd.CommandText = "RESTORE VERIFYONLY FROM DISK=@path WITH CHECKSUM, STOP_ON_ERROR";
                cmd.ExecuteNonQuery();
            }
        }

        public void Dispose() { connection.Dispose(); }
    }
}
