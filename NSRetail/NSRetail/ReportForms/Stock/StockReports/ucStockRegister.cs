using DevExpress.XtraEditors;
using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;

namespace NSRetail.ReportForms.Stock.StockReports
{
    public partial class ucStockRegister : SearchCriteriaBase
    {
        private readonly string procedureName;
        private bool UsesGrossProfitLayout => procedureName == "USP_RPT_STOCK_REGISTER_BRANCH_V2";

        public ucStockRegister() : this("USP_RPT_STOCK_REGISTER_BRANCH")
        {
        }

        public ucStockRegister(string procedureName)
        {
            this.procedureName = procedureName;
            InitializeComponent();

            dtpFromDate.DateTime = DateTime.Today.AddDays(-7);
            dtpToDate.DateTime = DateTime.Today;
            MandatoryFields = new List<BaseEdit> { cmbBranch, dtpFromDate, dtpToDate, cmbBranch };
            IncludeSettingsCollection = new List<IncludeSettings>
            {
                new IncludeSettings("Closing Stock As On Date and Reconciliation", "IncludeClosingSnapshot",
                    new List<string> { "CLOSINGQUANTITY", "RECONCILIATIONQUANTITY" }, false)
            };

            var columnHeaders = new Dictionary<string, string>
            {
                { "HSNCODE", "HSN Code" },
                { "GSTCODE", "GST Rate" },
                { "STOCKUNIT", "Stock Unit" },
                { "OPENINGQUANTITY", "Opening Quantity" },
                { "OPENINGVALUE", "Opening Value (Excl. GST)" },
                { "PURCHASEQUANTITY", "Purchase Quantity" },
                { "PURCHASEVALUE", "Purchase Value (Excl. GST)" },
                { "DISPATCHINQUANTITY", "Dispatch In Quantity" },
                { "DISPATCHINVALUE", "Dispatch In Value (Excl. GST)" },
                { "DISPATCHOUTQUANTITY", "Dispatch Out Quantity" },
                { "DISPATCHOUTVALUE", "Dispatch Out Value (Excl. GST)" },
                { "SALEQUANTITY", "Sale Quantity" },
                { "SALEVALUE", "Sale Value (Excl. GST)" },
                { "CUSTOMERRETURNQUANTITY", "Customer Return Quantity" },
                { "CUSTOMERRETURNVALUE", "Customer Return Value (Excl. GST)" },
                { "BRANCHRETURNQUANTITY", "Branch Return Quantity" },
                { "BRANCHRETURNVALUE", "Branch Return Value (Excl. GST)" },
                { "SUPPLIERRETURNQUANTITY", "Supplier Return Quantity" },
                { "SUPPLIERRETURNVALUE", "Supplier Return Value (Excl. GST)" },
                { "STOCKADJUSTMENTQUANTITY", "Stock Adjustment Quantity" },
                { "STOCKADJUSTMENTVALUE", "Stock Adjustment Value (Excl. GST)" },
                { "CALCULATEDCLOSINGQUANTITY", "Calculated Closing Quantity" },
                { "CLOSINGQUANTITY", "Closing Quantity (As On Date)" },
                { "RECONCILIATIONQUANTITY", "Reconciliation Quantity (+/-)" },
                { "CLOSINGVALUE", "Closing Value (Excl. GST)" }
            };

            if (UsesGrossProfitLayout)
            {
                columnHeaders["OPENINGVALUE"] = "Opening Value";
                columnHeaders["PURCHASECOSTVALUE"] = "Purchase Value";
                columnHeaders["DISPATCHINQUANTITY"] = "Dispatch Quantity";
                columnHeaders["DISPATCHINVALUE"] = "Dispatch Value";
                columnHeaders["DISPATCHOUTVALUE"] = "Dispatch Out Value";
                columnHeaders["BRANCHRETURNVALUE"] = "Branch Return Value";
                columnHeaders["SALECOSTVALUE"] = "Sale Value";
                columnHeaders["SALEVALUE"] = "Billed Sales Value";
                columnHeaders["CUSTOMERRETURNVALUE"] = "Customer Return Value";
                columnHeaders["SUPPLIERRETURNVALUE"] = "Supplier Return Value";
                columnHeaders["STOCKADJUSTMENTVALUE"] = "Stock Adjustment Value";
                columnHeaders["CALCULATEDCLOSINGQUANTITY"] = "Closing Quantity";
                columnHeaders["CLOSINGVALUE"] = "Closing Value";
                columnHeaders["NETSALEQUANTITY"] = "Actual Sales Quantity";
                columnHeaders["NETSALEVALUEWOT"] = "Actual Sales Value";
                columnHeaders["NETCOSTVALUEWOT"] = "Cost of Actual Sales";
                columnHeaders["GROSSPROFIT"] = "Gross Profit";
                columnHeaders["GROSSMARGINPERCENT"] = "Gross Margin %";

                HiddenColumns = new List<string>
                {
                    "HSNCODE", "GSTCODE", "DISPATCHOUTQUANTITY", "DISPATCHOUTVALUE"
                };
                NonSummableColumns = new List<string> { "GROSSMARGINPERCENT" };
            }

            SetFocusControls(cmbBranch, dtpToDate, columnHeaders);
        }

        public override void ControlBoundCompleted()
        {
            DataView branches = new DataView(Utility.GetBranchList())
            {
                RowFilter = "ISWAREHOUSE = false AND BRANCHID NOT IN (45, 91, 92, 97, 100, 103)"
            };
            cmbBranch.Properties.DataSource = branches.ToTable();
            cmbBranch.Properties.ValueMember = "BRANCHID";
            cmbBranch.Properties.DisplayMember = "BRANCHNAME";
            cmbBranch.CheckAll();
        }

        public override bool ValidateMandatoryFields()
        {
            if (!base.ValidateMandatoryFields()) return false;
            if (dtpFromDate.DateTime.Date <= dtpToDate.DateTime.Date) return true;

            XtraMessageBox.Show("From Date must be on or before To Date.", "Stock Register",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            dtpFromDate.Focus();
            return false;
        }

        public override object GetData()
        {
            var reportData = GetReportData(procedureName, new Dictionary<string, object>
            {
                { "FromDate", dtpFromDate.DateTime.Date },
                { "ToDate", dtpToDate.DateTime.Date },
                { "BranchID", cmbBranch.EditValue },
                { "CategoryID", Utility.CategoryID == 13 ? string.Empty : Utility.CategoryID.ToString() }
            });
            if (UsesGrossProfitLayout && reportData is DataTable table && table.Columns.Contains("PURCHASEVALUE"))
                table.Columns.Remove("PURCHASEVALUE");

            return reportData;
        }
    }
}
