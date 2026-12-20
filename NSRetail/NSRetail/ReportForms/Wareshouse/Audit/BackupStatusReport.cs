using Dropbox.Api;
using Dropbox.Api.Files;
using NSRetail.Utilities;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Security.Authentication;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace NSRetail.ReportForms.Wareshouse.Audit
{
    internal sealed class BackupFile
    {
        public string Source { get; set; }
        public string FileName { get; set; }
        public DateTime? BackupTime { get; set; }
        public DateTime? Uploaded { get; set; }
        public string Size { get; set; }
        public string Status { get; set; }
    }

    internal sealed class BackupStatusReport
    {
        private const string Root = "/NSRetail/Backups/Database_BackUps/";
        private static readonly TimeSpan IndiaOffset = TimeSpan.FromMinutes(330);
        private static readonly HttpClient Transport = new HttpClient(
            new HttpClientHandler { SslProtocols = SslProtocols.Tls12 });
        internal static DateTime Now => DateTimeOffset.UtcNow.ToOffset(IndiaOffset).DateTime;
        private static readonly Regex Timestamp = new Regex(
            @"_(?<date>\d{4}_?\d{2}_?\d{2})_(?<time>\d{5,6})(?:_\d+)?\.(?:bak|trn)$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public string Source { get; }
        public string Schedule => scheduledHour == 23 ? "11:00 PM" : "12:00 AM";
        public DateTime? LatestBackup => latest?.BackupTime;
        public DateTime? Uploaded => latest?.Uploaded;
        public string Size => latest?.Size;
        public string Freshness { get; private set; }
        public string LogCount => LogIssue ?? (missingLogs.Count == 0
            ? Logs.Count.ToString() : $"{Logs.Count} ({missingLogs.Count} missing)");
        internal const string Missing = "Missing in Dropbox";
        private readonly List<DateTime> missingLogs = new List<DateTime>();
        internal string LogIssue { get; private set; }
        internal string FullIssue { get; private set; }
        internal List<BackupFile> Logs { get; } = new List<BackupFile>();
        internal List<BackupFile> Full { get; } = new List<BackupFile>();
        private readonly int scheduledHour;
        private DateTime due;
        private BackupFile latest;

        internal BackupStatusReport(string source, int hour)
        {
            Source = source;
            scheduledHour = hour;
        }

        internal void Evaluate(DateTime now)
        {
            due = now.Date.AddHours(scheduledHour);
            if (due > now) due = due.AddDays(-1);
            latest = Full.Where(x => x.Status == "Uploaded" && x.BackupTime <= now)
                .OrderByDescending(x => x.BackupTime).FirstOrDefault();
            if (FullIssue != null) Freshness = "Unable to verify";
            else if (latest?.BackupTime >= due) Freshness = "Up to date";
            else if (Full.Any(x => x.BackupTime == null && x.Uploaded >= due)) Freshness = "Unable to verify";
            else Freshness = now < due.AddHours(2) ? "Awaiting completion" : "Overdue";
            CheckLogIntervals(now);
        }

        private void CheckLogIntervals(DateTime now)
        {
            missingLogs.Clear();
            // Only Warehouse has a confirmed 08:00-20:00 log schedule. Older files
            // can be removed by nightly cleanup. Allow one interval for upload.
            if (Source != "Warehouse" || LogIssue != null || FullIssue != null) return;
            var present = new HashSet<DateTime>();
            foreach (var log in Logs.Where(x => x.BackupTime.HasValue && x.Status == "Uploaded" &&
                Regex.IsMatch(x.FileName, @"^NSRetail_LOG_[0-9]{8}_[0-9]{5,6}\.trn\z", RegexOptions.IgnoreCase)))
            {
                var time = log.BackupTime.Value;
                present.Add(time.Date.AddMinutes(time.Hour * 60 + time.Minute / 15 * 15));
            }
            var start = latest?.BackupTime ?? now.Date;
            for (var day = start.Date; day <= now.Date; day = day.AddDays(1))
            {
                for (var slot = day.AddHours(8); slot <= day.AddHours(20); slot = slot.AddMinutes(15))
                {
                    if (slot > start && slot.AddMinutes(15) <= now && !present.Contains(slot))
                        missingLogs.Add(slot);
                }
            }
        }

        internal IEnumerable<BackupFile> History(DateTime from, DateTime to, bool logs)
        {
            var files = logs ? Logs : Full;
            foreach (var item in files)
            {
                var date = (item.BackupTime ?? item.Uploaded).Value.Date;
                if (date >= from && date <= to) yield return item;
            }
            if (logs)
            {
                foreach (var slot in missingLogs.Where(x => x.Date >= from && x.Date <= to))
                    yield return new BackupFile { Source = Source, BackupTime = slot, Status = Missing };
                yield break;
            }
            if (FullIssue != null) yield break;

            var dates = new HashSet<DateTime>(Full.Where(x => x.BackupTime.HasValue)
                .Select(x => x.BackupTime.Value.Date));
            for (var day = from; day <= to && day <= due.Date; day = day.AddDays(1))
            {
                if (dates.Contains(day)) continue;
                yield return new BackupFile
                {
                    Source = Source, BackupTime = day.AddHours(scheduledHour),
                    Status = day == due.Date && Freshness != "Overdue" ? Freshness : Missing
                };
            }
        }

        internal static BackupFile Parse(string source, string name, DateTime modifiedUtc, ulong bytes)
        {
            var match = Timestamp.Match(name);
            DateTime stamp;
            bool parsed = DateTime.TryParseExact(match.Groups["date"].Value.Replace("_", "") +
                match.Groups["time"].Value.PadLeft(6, '0'), "yyyyMMddHHmmss", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out stamp);
            double size = bytes;
            string[] units = { "B", "KB", "MB", "GB", "TB" };
            int i = 0;
            while (size >= 1024 && i < units.Length - 1) { size /= 1024; i++; }
            return new BackupFile
            {
                Source = source, FileName = name, BackupTime = parsed ? stamp : (DateTime?)null,
                Uploaded = DateTime.SpecifyKind(modifiedUtc.Add(IndiaOffset), DateTimeKind.Unspecified),
                Size = size.ToString("0.##") + " " + units[i],
                Status = bytes == 0 ? "Empty file" : parsed ? "Uploaded" : "Unknown backup date"
            };
        }

        private async Task ReadFolder(DropboxClient client, bool logs)
        {
            var files = new List<BackupFile>();
            try
            {
                string path = Root + Source + (logs ? "/Logs" : "");
                var page = await client.Files.ListFolderAsync(path).ConfigureAwait(false);
                while (true)
                {
                    foreach (var entry in page.Entries)
                    {
                        if (!entry.IsFile || !entry.Name.EndsWith(logs ? ".trn" : ".bak",
                            StringComparison.OrdinalIgnoreCase)) continue;
                        files.Add(Parse(Source, entry.Name, entry.AsFile.ServerModified, entry.AsFile.Size));
                    }
                    if (!page.HasMore) break;
                    page = await client.Files.ListFolderContinueAsync(page.Cursor).ConfigureAwait(false);
                }
                (logs ? Logs : Full).AddRange(files);
            }
            catch (ApiException<ListFolderError> error) when (error.ErrorResponse.IsPath &&
                error.ErrorResponse.AsPath.Value.IsNotFound)
            {
                if (logs) LogIssue = Source == "Warehouse" ? "Folder missing" : "Not configured";
                else FullIssue = "Backup folder not found";
            }
            catch (Exception)
            {
                // Do not report missing dates from a partial listing or expose credential details.
                if (logs) LogIssue = "Unable to verify";
                else FullIssue = "Dropbox listing failed";
            }
        }

        internal static async Task<BackupStatusReport[]> LoadAsync()
        {
            // Keep TLS requirements local to this report on older .NET Framework hosts.
            var options = DropBoxRepository.GetDropboxOptions();
            var config = new DropboxClientConfig("NSRetailBackupStatus") { HttpClient = Transport };
            var reports = new[] { new BackupStatusReport("Warehouse", 23), new BackupStatusReport("Cloud", 0) };
            using (var client = string.IsNullOrWhiteSpace(options.AppKey) || string.IsNullOrWhiteSpace(options.AppSecret)
                ? new DropboxClient(options.AccessToken, config)
                : new DropboxClient(options.AccessToken, options.AppKey, options.AppSecret, config))
            {
                await Task.WhenAll(reports.SelectMany(r => new[] { r.ReadFolder(client, false),
                    r.ReadFolder(client, true) })).ConfigureAwait(false);
            }
            var now = Now;
            foreach (var report in reports) report.Evaluate(now);
            return reports;
        }
    }
}
