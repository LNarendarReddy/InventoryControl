using Dropbox.Api;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace BackupUploadAPI
{
    internal sealed class LogTransfers
    {
        private class Receipt
        {
            public string Name, Hash, Destination, Revision, Error;
            public DateTime Created;
            public DateTime? Verified, Uploaded, Deleted;
            public int Retries;
        }

        private readonly string history;
        private readonly Dictionary<string, Receipt> entries;

        private LogTransfers(string folder)
        {
            history = Path.Combine(folder, "NSRetail_LogUploads.json");
            entries = File.Exists(history)
                ? JsonConvert.DeserializeObject<Dictionary<string, Receipt>>(File.ReadAllText(history))
                : new Dictionary<string, Receipt>();
            if (entries == null) throw new InvalidDataException("Invalid upload history.");
        }

        private void Save()
        {
            string temp = history + ".tmp";
            File.WriteAllText(temp, JsonConvert.SerializeObject(entries, Formatting.Indented));
            if (File.Exists(history)) File.Replace(temp, history, null);
            else File.Move(temp, history);
        }

        // Agent already has Modify on the log directory. Keep the executable directory read-only.
        internal static DirectoryInfo OpenHistoryFolder(string application, string logSource)
        {
            if (!Directory.Exists(logSource))
                throw new DirectoryNotFoundException("Create ProdLogSource and grant Agent access: " + logSource);

            string original = Path.Combine(application, "UploadHistory");
            string current = Path.Combine(logSource, "UploadHistory");
            // All three commands must take the same lock, even under different Windows accounts.
            if (Directory.Exists(original))
            {
                if (Directory.Exists(current) &&
                    !string.Equals(Path.GetFullPath(original), Path.GetFullPath(current), StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Two UploadHistory directories found. Reconcile before continuing: "
                        + original + " and " + current);
                return new DirectoryInfo(original);
            }
            return Directory.CreateDirectory(current);
        }

        public static int Run(string[] args)
        {
            var folder = OpenHistoryFolder(AppDomain.CurrentDomain.BaseDirectory, Program.Setting("ProdLogSource"));
            using (File.Open(Path.Combine(folder.FullName, "transfer.lock"), FileMode.OpenOrCreate,
                             FileAccess.ReadWrite, FileShare.None))
            using (var catalog = new BackupCatalog())
            {
                var state = new LogTransfers(folder.FullName);
                var logs = catalog.Read("ProdLog");
                foreach (string name in catalog.UnexpectedLogs)
                    Console.Error.WriteLine("Unexpected managed log filename in msdb: " + name);
                if (catalog.UnexpectedLogs.Count > 0 && args[0] == "ProdLogCleanup")
                    throw new InvalidDataException("Cleanup blocked by unexpected log filenames.");
                if (logs.GroupBy(b => b.Name).Any(g => g.Count() != 1))
                    throw new InvalidDataException("Ambiguous log backup filenames.");
                if (args[0] == "ProdLogStatus")
                {
                    int pending = 0;
                    foreach (var log in logs)
                    {
                        Receipt item;
                        if (state.entries.TryGetValue(log.Id, out item) && item.Deleted.HasValue) continue;
                        bool ready = item != null && item.Uploaded.HasValue && item.Error == null;
                        if (!ready) pending++;
                        Console.WriteLine("{0} {1} {2}", log.Name, ready ? "Uploaded" : "Pending", item?.Error);
                    }
                    Console.WriteLine("Pending or failed: " + pending);
                    return catalog.UnexpectedLogs.Count == 0 ? 0 : 1;
                }
                using (var client = DropboxFastRepository.OpenClient())
                {
                    if (args[0] == "ProdLogCleanup")
                    {
                        if (args.Length != 2) throw new ArgumentException("Expected this run's full backup name.");
                        var full = catalog.Read("Prod", args[1]).Single();
                        catalog.RequireNightlySuccess(full);
                        using (var stream = File.OpenRead(full.Path))
                        {
                            catalog.Verify(full);
                            Program.Confirm(Program.Find(client, Program.Remote("Prod", full.Name)),
                                stream.Length, Program.ContentHash(full.Path));
                            state.Cleanup(client, logs.Where(log => log.CoveredBy(full)).ToList());
                        }
                    }
                    else state.Upload(client, catalog, logs);
                }
                // Process valid backups even when another managed filename needs attention.
                if (catalog.UnexpectedLogs.Count > 0)
                    throw new InvalidDataException("Unrecognized managed log: " + catalog.UnexpectedLogs[0]);
                return 0;
            }
        }

        private void Upload(DropboxClient client, BackupCatalog catalog, List<Backup> logs)
        {
            int retries = int.Parse(Program.Setting("UploadRetryCount"));
            int delay = int.Parse(Program.Setting("UploadRetryDelaySeconds"));
            if (retries < 0 || retries > 10 || delay < 0 || delay > 600)
                throw new InvalidDataException("Invalid retry settings.");
            int sent = 0;
            bool folderReady = false;
            foreach (var backup in logs)
            {
                Receipt item;
                if (!entries.TryGetValue(backup.Id, out item))
                    entries.Add(backup.Id, item = new Receipt { Name = backup.Name, Created = backup.Finished,
                        Destination = Program.Remote("ProdLog", backup.Name) });
                if (item.Deleted.HasValue || item.Uploaded.HasValue) continue;
                try
                {
                    if (item.Name != backup.Name || item.Destination != Program.Remote("ProdLog", backup.Name))
                        throw new InvalidDataException("Upload destination changed.");
                    using (File.OpenRead(backup.Path))
                    {
                        catalog.Verify(backup);
                        item.Verified = DateTime.UtcNow;
                        string hash = Program.ContentHash(backup.Path);
                        if (item.Hash != null && item.Hash != hash) throw new InvalidDataException("Log changed.");
                        item.Hash = hash;
                        Save();
                        for (int attempt = 0; ; attempt++)
                        {
                            try
                            {
                                if (!folderReady)
                                {
                                    Program.EnsureLogFolder(client);
                                    folderReady = true;
                                }
                                var remote = Program.Send(client, backup.Path, item.Destination, hash);
                                item.Revision = remote.Rev;
                                item.Uploaded = DateTime.UtcNow;
                                item.Error = null;
                                sent++;
                                break;
                            }
                            catch (Exception ex) when (attempt < retries &&
                                (ex is System.Net.Http.HttpRequestException || ex is TimeoutException ||
                                 ex is OperationCanceledException || ex is RetryException || ex is System.Net.WebException))
                            {
                                item.Retries++;
                                item.Error = ex.Message;
                                Save();
                                Thread.Sleep(TimeSpan.FromSeconds(delay));
                            }
                        }
                    }
                    Save();
                }
                catch (Exception ex)
                {
                    item.Error = ex.Message;
                    Save();
                    Console.Error.WriteLine("Pending: " + backup.Name);
                    throw;
                }
            }
            Console.WriteLine("Transaction logs confirmed this run: " + sent);
        }

        private void Cleanup(DropboxClient client, List<Backup> covered)
        {
            var candidates = new List<Backup>();
            foreach (var log in covered)
            {
                Receipt item;
                if (entries.TryGetValue(log.Id, out item) && item.Deleted.HasValue) continue;
                if (item == null || !item.Verified.HasValue || !item.Uploaded.HasValue ||
                    item.Name != log.Name || item.Destination != Program.Remote("ProdLog", log.Name) ||
                    string.IsNullOrEmpty(item.Revision))
                    throw new InvalidDataException("Cleanup blocked by pending or unknown log: " + log.Name);
                candidates.Add(log);
            }
            foreach (var log in candidates)
            {
                var item = entries[log.Id];
                var remote = Program.Find(client, item.Destination);
                if (remote != null && (remote.Rev != item.Revision || remote.ContentHash != item.Hash))
                    throw new InvalidDataException("Dropbox file changed: " + log.Name);

                // Delete locally first. A permission failure or file lock leaves Dropbox intact.
                // If Dropbox fails, the receipt remains pending for the next successful night.
                DeleteCoveredLocalFile(log.Path, item.Hash);
                if (remote != null)
                    client.Files.DeleteV2Async(item.Destination, item.Revision).GetAwaiter().GetResult();
                item.Deleted = DateTime.UtcNow;
                Save();
            }
            Console.WriteLine("Covered transaction logs cleaned: " + candidates.Count);
        }

        internal static void DeleteCoveredLocalFile(string path, string expectedHash)
        {
            FileAttributes attributes;
            try { attributes = File.GetAttributes(path); }
            catch (FileNotFoundException) { return; } // Retry after a previous local deletion.
            if ((attributes & (FileAttributes.ReparsePoint | FileAttributes.Directory | FileAttributes.ReadOnly)) != 0)
                throw new InvalidDataException("Cannot safely remove local log: " + path);
            if (Program.ContentHash(path) != expectedHash)
                throw new InvalidDataException("Local log changed: " + path);
            File.Delete(path);
        }
    }
}
