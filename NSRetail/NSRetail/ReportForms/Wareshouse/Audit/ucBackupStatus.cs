using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using NSRetail.Utilities;
using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NSRetail.ReportForms.Wareshouse.Audit
{
    public partial class ucBackupStatus : XtraUserControl
    {
        internal const string AuditReportsIdentifier = "4DF4990B-D9C0-4064-8D6D-0BED4B28DD83";
        internal const string WorkflowIdentifier = "914D8BBA-0CDB-4445-B31F-0D178F0F4579";
        internal static bool CanView => AccessUtility.HasAccess(AuditReportsIdentifier)
            && AccessUtility.HasAccess(WorkflowIdentifier);

        private BackupStatusReport[] reports;
        private bool loading;

        public ucBackupStatus()
        {
            InitializeComponent();
            database.SelectedIndex = 0;
            toDate.DateTime = BackupStatusReport.Now.Date;
            fromDate.DateTime = toDate.DateTime.AddDays(-7);
            export.Enabled = false;
        }

        internal async Task RefreshReportAsync()
        {
            if (loading || !CanView) return;
            loading = true;
            refresh.Enabled = export.Enabled = false;
            reports = null;
            summaryGrid.DataSource = fullGrid.DataSource = logsGrid.DataSource = null;
            checkedAt.Text = "Checking Dropbox...";
            footer.Text = string.Empty;
            try
            {
                var result = await Task.Run(BackupStatusReport.LoadAsync);
                if (IsDisposed || Disposing || !CanView) return;
                reports = result;
                checkedAt.Text = "Dropbox check  •  " + BackupStatusReport.Now.ToString("dd MMM yyyy HH:mm:ss") + " IST";
                ApplyFilters();
            }
            catch (Exception)
            {
                if (IsDisposed || Disposing) return;
                checkedAt.Text = "Unable to verify";
                footer.Text = "Check the Warehouse Dropbox configuration, folder access and network, then refresh.";
            }
            finally
            {
                loading = false;
                if (!IsDisposed && !Disposing) refresh.Enabled = true;
            }
        }

        private void ApplyFilters()
        {
            if (reports == null || !CanView) return;
            var selected = reports.Where(r => database.SelectedIndex == 0 || database.Text == r.Source).ToList();
            summaryGrid.DataSource = selected;
            if (fromDate.EditValue == null || toDate.EditValue == null ||
                fromDate.DateTime.Date > toDate.DateTime.Date)
            {
                fullGrid.DataSource = logsGrid.DataSource = null;
                export.Enabled = false;
                footer.Text = "Select a valid date range.";
                return;
            }

            DateTime from = fromDate.DateTime.Date, to = toDate.DateTime.Date;
            bool logs = tabs.SelectedTabPage == logPage;
            var files = selected.SelectMany(r => r.History(from, to, logs))
                .OrderByDescending(r => r.BackupTime ?? r.Uploaded).ThenBy(r => r.Source).ToList();
            var grid = logs ? logsGrid : fullGrid;
            grid.DataSource = files;
            export.Enabled = files.Count > 0;
            var notices = selected.Where(r => (logs ? r.LogIssue : r.FullIssue) != null)
                .Select(r => r.Source + " — " + (logs ? r.LogIssue : r.FullIssue));
            int missing = files.Count(x => x.Status == BackupStatusReport.Missing);
            footer.Text = string.Join("    |    ", new[] {
                logs ? $"{files.Count - missing} log files, {missing} missing intervals" : files.Count + " backup entries",
                logs ? "Warehouse gaps appear after 15 minutes." : "Full backups have a two-hour upload window.",
                "Uploaded time uses Dropbox server modification time."
            }.Concat(notices));
        }

        private void View_RowCellStyle(object sender, RowCellStyleEventArgs e)
        {
            if (e.RowHandle < 0) return;
            string status = Convert.ToString(e.CellValue);
            if (e.Column.FieldName == "LogCount")
            {
                if (status == "Not configured" || int.TryParse(status, out _)) return;
            }
            else if (e.Column.FieldName != "Freshness" && e.Column.FieldName != "Status") return;
            if (status == "Uploaded" || status == "Up to date")
            {
                e.Appearance.BackColor = Color.Honeydew;
                e.Appearance.ForeColor = Color.DarkGreen;
            }
            else if (status == "Awaiting completion")
            {
                e.Appearance.BackColor = Color.LemonChiffon;
                e.Appearance.ForeColor = Color.SaddleBrown;
            }
            else
            {
                e.Appearance.BackColor = Color.MistyRose;
                e.Appearance.ForeColor = Color.DarkRed;
            }
        }

        private void TabChanged(object sender, DevExpress.XtraTab.TabPageChangedEventArgs e) => ApplyFilters();
        private void FilterChanged(object sender, EventArgs e) => ApplyFilters();
        private async void Refresh_Click(object sender, EventArgs e) => await RefreshReportAsync();
        private void Close_Click(object sender, EventArgs e) => FindForm()?.Close();

        private void Export_Click(object sender, EventArgs e)
        {
            if (!CanView || reports == null) return;
            bool logs = tabs.SelectedTabPage == logPage;
            using (var dialog = new SaveFileDialog {
                FileName = (logs ? "TransactionLogs_" : "FullBackups_") + database.Text,
                Filter = "Excel Workbook (*.xlsx)|*.xlsx", DefaultExt = "xlsx" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK || !CanView) return;
                try { (logs ? logsGrid : fullGrid).ExportToXlsx(dialog.FileName); }
                catch (Exception ex) { ErrorManagement.ErrorMgmt.ShowError(ex); }
            }
        }
    }
}
