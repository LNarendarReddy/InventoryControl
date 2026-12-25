using DataAccess;
using DevExpress.Utils.Menu;
using DevExpress.XtraEditors;
using DevExpress.XtraSplashScreen;
using ErrorManagement;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web.UI;
using System.Windows.Forms;
using static DevExpress.Utils.Diagnostics.GUIResources;

namespace NSRetail.ReportForms.Stock.StockReports
{
    public partial class frmItemSummary : XtraForm
    {
        private Dictionary<string, object> loadedCriteria;

        public frmItemSummary()
        {
            InitializeComponent();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                Close();
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void frmItemSummary_Load(object sender, EventArgs e)
        {
            sluItemCode.Properties.DataSource = Utility.GetItemCodeList();
            sluItemCode.Properties.ValueMember = "ITEMID";
            sluItemCode.Properties.DisplayMember = "ITEMNAME";
            
            new SearchCriteriaBase().BindBranch(cmbBranch);

            dtFromDate.EditValue = DateTime.Now.AddDays(-7);
            dtToDate.EditValue = DateTime.Now;
        }

        private void btnShow_Click(object sender, EventArgs e)
        {
            if(sluItemCode.EditValue == null)
            {
                XtraMessageBox.Show("Item code not set", "Mandatory", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                sluItemCode.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(Convert.ToString(cmbBranch.EditValue))
                || dtFromDate.EditValue == null || dtToDate.EditValue == null
                || dtFromDate.DateTime.Date > dtToDate.DateTime.Date)
            {
                XtraMessageBox.Show("Select a location and a valid date range.", "Item Summary");
                return;
            }

            IOverlaySplashScreenHandle handle = SplashScreenManager.ShowOverlayForm(this);
            try
            {
                var criteria = new Dictionary<string, object>
                {
                    { "BranchID", cmbBranch.EditValue },
                    { "FromDate", dtFromDate.DateTime.Date },
                    { "ToDate", dtToDate.DateTime.Date },
                    { "ItemID", sluItemCode.EditValue }
                };

                DataSet results = new ReportRepository().GetReportDataset("USP_RPT_ITEMSUMMARY", criteria);
                loadedCriteria = criteria;
                gcItemSummary.DataSource = results.Tables[0];
                gcPurchase.DataSource = results.Tables[1];
            }
            catch (Exception ex)
            {
                ErrorManagement.ErrorMgmt.ShowError(ex);
                ErrorManagement.AppLog.Error(ex);
            }
            finally
            {
                if (handle != null) SplashScreenManager.CloseOverlayForm(handle);
            }
        }

        private void btnViewReport_Click(object sender, EventArgs e)
        {
            gcItemSummary.ShowRibbonPrintPreview();
        }

        private void gvItemSummary_PopupMenuShowing(object sender, DevExpress.XtraGrid.Views.Grid.PopupMenuShowingEventArgs e)
        {
            if (loadedCriteria == null || gvItemSummary.FocusedRowHandle < 0 || e.Menu == null)
                return;
            e.Menu.Items.Add(new DXMenuItem("View Detail", new EventHandler(OnViewDetail_Click)));
        }

        void OnViewDetail_Click(object sender, EventArgs e)
        {
            IOverlaySplashScreenHandle handle = SplashScreenManager.ShowOverlayForm(this);
            try
            {
                // Use the dates, SKU and location group that produced the displayed row.
                var criteria = new Dictionary<string, object>(loadedCriteria)
                {
                    ["SelectedBranches"] = loadedCriteria["BranchID"],
                    ["BranchID"] = gvItemSummary.GetFocusedRowCellValue("BRANCHID"),
                    ["IncludeBillNumber"] = chkIncludeBillNumber.Checked
                };
                DataSet results = new ReportRepository().GetReportDataset("USP_RPT_ITEMSUMMARYDETAILS", criteria);
                using (var details = new frmItemSummaryDetail(results, chkIncludeBillNumber.Checked))
                {
                    SplashScreenManager.CloseOverlayForm(handle);
                    handle = null;
                    details.ShowDialog(this);
                }
            }
            catch (Exception ex)
            {
                ErrorManagement.ErrorMgmt.ShowError(ex);
                ErrorManagement.AppLog.Error(ex);
            }
            finally
            {
                if (handle != null) SplashScreenManager.CloseOverlayForm(handle);
            }
        }
    }
}