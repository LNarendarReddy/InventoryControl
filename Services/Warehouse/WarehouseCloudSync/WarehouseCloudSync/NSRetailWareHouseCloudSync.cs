using System;
using System.ServiceProcess;

namespace WarehouseCloudSync
{
    public partial class NSRetailWareHouseCloudSync : ServiceBase
    {
        // A day closure batch may run for up to 10 minutes. Windows waits this long on a normal stop.
        private static readonly TimeSpan StopTimeout = TimeSpan.FromMinutes(10);

        private ApplicationCoordinator coordinator;

        public NSRetailWareHouseCloudSync()
        {
            InitializeComponent();
            CanShutdown = true;
        }

        protected override void OnStart(string[] args)
        {
            if (!Program.TryAcquireSingleInstance())
            {
                SyncData.WriteLine("Not started, because another copy of the warehouse sync is running. Close it and start the service again.");
                throw new InvalidOperationException("Another copy of the warehouse sync is running.");
            }

            SyncData.WriteLine("Service started.");
            coordinator = new ApplicationCoordinator();
            coordinator.Start();
        }

        protected override void OnStop()
        {
            if (coordinator == null) return;

            SyncData.WriteLine("Service is stopping. Waiting for the current step to finish.");
            coordinator.RequestStop();

            DateTime giveUpAt = DateTime.UtcNow + StopTimeout;
            bool finished = false;
            while (!finished && DateTime.UtcNow < giveUpAt)
            {
                RequestAdditionalTime(30000);
                finished = coordinator.WaitForStop(TimeSpan.FromSeconds(10));
            }

            SyncData.WriteLine(finished ? "Service stopped." : "Service stopped before the current step finished.");
        }

        protected override void OnShutdown()
        {
            // Windows gives only a few seconds here. The database undoes an unfinished day closure batch.
            SyncData.WriteLine("The machine is shutting down.");
            coordinator?.RequestStop();
            coordinator?.WaitForStop(TimeSpan.FromSeconds(3));
        }
    }
}
