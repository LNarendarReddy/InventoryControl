using System;
using System.Configuration;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading;
using WarehouseCloudSync.Data;

namespace WarehouseCloudSync
{
    public class SyncData
    {
        static string logPath = null;
        static string dailyLogFolder = null;
        static DateTime dailyLogCleanedOn;
        static readonly object dailyLogLock = new object();
        const string DailyLogPrefix = "WarehouseSync-";
        const int DailyLogKeepDays = 30;

        public SyncData() 
        {
            logPath = ConfigurationManager.AppSettings.Keys.Cast<string>().Any(x => x == "TelemetryLogFile")
                ? ConfigurationManager.AppSettings["TelemetryLogFile"].ToString()
                : null;

            if(!string.IsNullOrEmpty(logPath) && !File.Exists(logPath))
            {
                File.AppendAllText(logPath, "File created \n");
            }
        }
        public void StartSync()
        {
            while (true)
            {
                ExecuteSyncCycle();
                Thread.Sleep(5 * 60 * 1000);
            }
        }

        public void ExecuteSyncCycle(CancellationToken cancellationToken = default(CancellationToken))
        {
            try
            {
                int BranchID = 45;
                DateTime syncStartTime = DateTime.Now.AddMinutes(-5);
                WriteWarehouseLine($"Warehouse sync started at {syncStartTime.ToLongTimeString()}");
                WarehouseRepository warehouseRepository = new WarehouseRepository();
                CloudRepository cloudRepository = new CloudRepository();
                cancellationToken.ThrowIfCancellationRequested();
                DataTable dtEntity = cloudRepository.GetEntityData(BranchID, "ToCloud");

                //do stock moves so that item price changes can be picked before sync starts
                WriteWarehouseLine("Proccesing stock move started");
                warehouseRepository.ProccessStockMove();
                WriteWarehouseLine("Proccesing stock move completed");

                foreach (DataRow entityRow in dtEntity.Rows)
                {
                    // Stops only between entities, so an entity is never left half way.
                    cancellationToken.ThrowIfCancellationRequested();
                    string entityName = entityRow["ENTITYNAME"].ToString();
                    DataTable dtEntityWiseData = warehouseRepository.GetEntityWiseData(entityName, entityRow["SYNCDATE"]);
                    WriteWarehouseLine($"Found {dtEntityWiseData.Rows.Count} records to up sync in entity : {entityName} ");
                    if (dtEntityWiseData?.Rows.Count > 0)
                    {
                        cloudRepository.SaveData(entityName, dtEntityWiseData);
                        cloudRepository.UpdateEntitySyncStatus(entityRow["ENTITYSYNCSTATUSID"], syncStartTime);
                    }
                }

                // start down sync from cloud
                dtEntity = cloudRepository.GetEntityData(BranchID, "FromCloud");
                foreach (DataRow entityRow in dtEntity.Rows)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    string entityName = entityRow["ENTITYNAME"].ToString();
                    DataTable dtEntityWiseData = cloudRepository.GetEntityWiseData(entityName, entityRow["SYNCDATE"]);
                    WriteWarehouseLine($"Found {dtEntityWiseData.Rows.Count} records to down sync in entity : {entityName} ");
                    if (dtEntityWiseData?.Rows.Count > 0)
                    {
                        warehouseRepository.SaveData(entityName, dtEntityWiseData);
                        cloudRepository.UpdateEntitySyncStatus(entityRow["ENTITYSYNCSTATUSID"], syncStartTime);
                    }
                }
                
                cancellationToken.ThrowIfCancellationRequested();
                WriteWarehouseLine("Proccesing Dayclosures started");
                warehouseRepository.ProccessDayClosures(cancellationToken);
                WriteWarehouseLine("Proccesing Dayclosures completed");

                WriteWarehouseLine($"Warehouse sync completed");
            }
            catch (OperationCanceledException)
            {
                WriteWarehouseLine("Warehouse sync stopped between steps. The next start continues from here.");
            }
            catch (Exception ex)
            {
                WriteWarehouseLine(ex.Message);
                WriteWarehouseLine(ex.StackTrace);
            }
        }

        /// <summary>
        /// Writes one log file per day in the logs folder beside the program. A Windows service has no console window.
        /// </summary>
        public static void EnableDailyLog()
        {
            dailyLogFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");
        }

        private static void WriteDailyLog(string formattedLine)
        {
            if (dailyLogFolder == null) return;

            // A logging problem, such as a full disk, must never stop the sync.
            try
            {
                lock (dailyLogLock)
                {
                    DateTime today = DateTime.Today;
                    if (dailyLogCleanedOn != today)
                    {
                        Directory.CreateDirectory(dailyLogFolder);
                        foreach (string file in Directory.GetFiles(dailyLogFolder, DailyLogPrefix + "*.log"))
                        {
                            if (File.GetLastWriteTime(file) < today.AddDays(-DailyLogKeepDays)) File.Delete(file);
                        }
                        dailyLogCleanedOn = today;
                    }
                    File.AppendAllText(Path.Combine(dailyLogFolder, $"{DailyLogPrefix}{today:yyyyMMdd}.log"), formattedLine + Environment.NewLine);
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public static void WriteWarehouseLine(string line)
        {
            WriteLine("WH_SYNC", line);
        }

        public static void WriteHomeDeliveryLine(string line)
        {
            WriteLine("HOME_DELIVERY", line);
        }

        public static void WriteLine(string line)
        {
            WriteLine("SYSTEM", line);
        }

        private static void WriteLine(string prefix, string line)
        {
            string formattedLine = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{prefix}] {line}";
            Console.WriteLine(formattedLine);
            WriteDailyLog(formattedLine);

            if (string.IsNullOrEmpty(logPath)) return;

            File.AppendAllText(logPath, $"{formattedLine}\n");
        }
    }
}
