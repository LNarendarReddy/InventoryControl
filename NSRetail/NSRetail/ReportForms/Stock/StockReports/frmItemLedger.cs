using DataAccess;
using DevExpress.XtraSplashScreen;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace NSRetail.ReportForms.Stock.StockReports
{
    public partial class frmItemLedger : DevExpress.XtraEditors.XtraForm
    {
        ReportRepository reportRepository = new ReportRepository();
        public frmItemLedger()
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

        private void frmItemLedger_Load(object sender, EventArgs e)
        {
            sluSKUCode.Properties.DataSource = Utility.GetItemCodeList();
            sluSKUCode.Properties.ValueMember = "ITEMID";
            sluSKUCode.Properties.DisplayMember = "ITEMNAME";

            cmbBranch.Properties.DataSource = Utility.GetBranchList();
            cmbBranch.Properties.ValueMember = "BRANCHID";
            cmbBranch.Properties.DisplayMember = "BRANCHNAME";

            dtFromDate.EditValue = DateTime.Now.AddDays(-7);
            dtToDate.EditValue = DateTime.Now;

            chkIncludeBranch.Checked = false;
            chkIncludeItem.Checked = false;
        }

        private void btnShow_Click(object sender, EventArgs e)
        {
            if (!dxValidationProvider1.Validate()) return;
            IOverlaySplashScreenHandle handle = SplashScreenManager.ShowOverlayForm(this);
            gcBrance.Visible = (bool)chkIncludeBranch.EditValue;
            gcItems.DataSource = null;
            txtQuantity.EditValue = null;
                        
            this.peMatched.EditValue = Properties.Resources.warning_16x16;

            try
            {
                Dictionary<string, object> searchCriteria = new Dictionary<string, object>()
                {
                    { "BranchID",  cmbBranch.EditValue }
                    , { "FromDate", dtFromDate.EditValue }
                    , { "ToDate", dtToDate.EditValue }
                    , { "ItemID", sluSKUCode.EditValue }
                    , { "IncludeBranch", chkIncludeBranch.EditValue }
                    , { "IncludeItem", chkIncludeItem.EditValue }
                };
                
                decimal? stockQuantity = null;
                DataSet ds = reportRepository.GetStockSummaryByID(sluSKUCode.EditValue, cmbBranch.EditValue);
                if (ds != null && ds.Tables[0].Rows.Count > 0)
                {
                    stockQuantity =
                        Convert.ToDecimal(!Convert.ToBoolean(ds.Tables[0].Rows[0]["ISOPENITEM"].ToString()) ? 
                        ds.Tables[0].Rows[0][0] : ds.Tables[0].Rows[0][1]);
                    txtQuantity.EditValue = stockQuantity;
                    if (ds.Tables[1].Rows.Count > 0)
                    {
                        txtInTransitQuantity.EditValue =
                            Convert.ToDecimal(!Convert.ToBoolean(ds.Tables[1].Rows[0]["ISOPENITEM"].ToString()) ?
                            ds.Tables[1].Rows[0][0] : ds.Tables[1].Rows[0][1]);
                    }
                    else
                    {
                        txtInTransitQuantity.EditValue = 0;
                    }
                }

                DataTable dtResult = reportRepository.GetReportData("USP_RPT_ITEMLEDGER", searchCriteria);
                int lastRowHandle = 0;
                if (dtResult.Rows.Count > 0)
                {
                    lastRowHandle = dtResult.Rows.Count - 1;
                    DataRow closingRow = dtResult.Rows[lastRowHandle];
                    if (stockQuantity.HasValue && !closingRow.IsNull("RUNNINGBAL"))
                    {
                        bool isMatched = stockQuantity.Value == Convert.ToDecimal(closingRow["RUNNINGBAL"]);
                        peMatched.EditValue = isMatched ? Properties.Resources.apply_16x16 : Properties.Resources.cancel_16x16;
                        closingRow["ISMATCHED"] = isMatched;
                    }
                }

                gcItems.DataSource = dtResult;
                gvItems.FocusedRowHandle = gvItems.GetRowHandle(lastRowHandle);

                gcSKUCode.Visible = Convert.ToBoolean(chkIncludeItem.CheckState);
                gcItemName.Visible = Convert.ToBoolean(chkIncludeItem.CheckState);
            }
            catch (Exception ex)
            {
                SplashScreenManager.CloseOverlayForm(handle);
                ErrorManagement.ErrorMgmt.ShowError(ex);
                ErrorManagement.AppLog.Error(ex);
            }
            finally 
            {
                SplashScreenManager.CloseOverlayForm(handle);
            }
        }

        private void btnViewReport_Click(object sender, EventArgs e)
        {
            gcItems.ShowRibbonPrintPreview();
        }

        private void cmbBranch_EditValueChanged(object sender, EventArgs e)
        {
            if(cmbBranch.EditValue.Equals(97))
            {
                chkIncludeItem.Enabled = true;
            }
            else
            {
                chkIncludeItem.Checked = false;
                chkIncludeItem.Enabled = false;
            }
        }

        private void gvItems_CustomDrawCell(object sender, DevExpress.XtraGrid.Views.Base.RowCellCustomDrawEventArgs e)
        {
            if (e.Column != gcRunningBal || string.IsNullOrEmpty(gvItems.GetRowCellValue(e.RowHandle, "ISMATCHED").ToString())) return;

            bool isMatched = Convert.ToBoolean(gvItems.GetRowCellValue(e.RowHandle, "ISMATCHED"));

            e.Appearance.ForeColor = isMatched ? Color.Green : Color.Red;
            e.Appearance.Font = new Font("Arial", 12, FontStyle.Bold);
            //e.Handled = true;
        }
    }
}