using DevExpress.XtraEditors;
using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;

namespace NSRetail.ReportForms.Stock.StockReports
{
    public partial class ucStockRegister : SearchCriteriaBase
    {
        private readonly char reportType;
        private bool useNewForRun = true;
        private bool UsesGrossProfitLayout => reportType != 'B' || useNewForRun;

        public ucStockRegister() : this('B')
        {
        }

        public ucStockRegister(char reportType)
        {
            this.reportType = reportType;
            InitializeComponent();

            dtpFromDate.DateTime = DateTime.Today.AddDays(-7);
            dtpToDate.DateTime = DateTime.Today;
            MandatoryFields = new List<BaseEdit> { cmbBranch, dtpFromDate, dtpToDate };
            IncludeSettingsCollection = new List<IncludeSettings>
            {
                new IncludeSettings("Closing Stock As On Date and Reconciliation", "IncludeClosingSnapshot",
                    new List<string> { "CLOSINGQUANTITY", "RECONCILIATIONQUANTITY" }, false)
            };

            ApplyReportLayout();
        }

        private void ApplyReportLayout()
        {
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

            HiddenColumns = null;
            NonSummableColumns = null;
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

                var hidden = new List<string> { "HSNCODE", "GSTCODE" };
                if (reportType == 'B')
                {
                    hidden.AddRange(new[] { "DISPATCHOUTQUANTITY", "DISPATCHOUTVALUE" });
                }
                else
                {
                    columnHeaders["DISPATCHINQUANTITY"] = "Dispatch In Quantity";
                    columnHeaders["DISPATCHINVALUE"] = "Dispatch In Value";
                    columnHeaders["BRANCHRETURNQUANTITY"] = "Branch Return In Quantity";
                    columnHeaders["BRANCHRETURNVALUE"] = "Branch Return In Value";
                }
                HiddenColumns = hidden;
                NonSummableColumns = new List<string> { "GROSSMARGINPERCENT" };
            }

            SetFocusControls(cmbBranch, dtpToDate, columnHeaders);
        }

        public override void ControlBoundCompleted()
        {
            DataView branches = new DataView(Utility.GetBranchList())
            {
                RowFilter = reportType == 'W' ? "BRANCHID = 45"
                    : reportType == 'D' ? "BRANCHID = 100"
                    : "ISWAREHOUSE = false AND BRANCHID NOT IN (45, 91, 92, 97, 100, 103)"
            };
            cmbBranch.Properties.DataSource = branches.ToTable();
            cmbBranch.Properties.ValueMember = "BRANCHID";
            cmbBranch.Properties.DisplayMember = "BRANCHNAME";
            cmbBranch.CheckAll();
        }

        public override bool ValidateMandatoryFields()
        {
            if (!base.ValidateMandatoryFields()) return false;
            if (dtpFromDate.DateTime.Date <= dtpToDate.DateTime.Date)
            {
                useNewForRun = Equals(rgReportVersion.EditValue, "New");
                ApplyReportLayout();
                return true;
            }

            XtraMessageBox.Show("From Date must be on or before To Date.", "Stock Register",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            dtpFromDate.Focus();
            return false;
        }

        public override object GetData()
        {
            var parameters = new Dictionary<string, object>
            {
                { "FromDate", dtpFromDate.DateTime.Date },
                { "ToDate", dtpToDate.DateTime.Date },
                { "CategoryID", Utility.CategoryID == 13 ? string.Empty : Utility.CategoryID.ToString() }
            };

            string procedureName;
            if (reportType == 'B')
            {
                procedureName = useNewForRun ? "USP_RPT_STOCK_REGISTER_BRANCH_V2" : "USP_RPT_STOCK_REGISTER_BRANCH";
                parameters["BranchID"] = cmbBranch.EditValue;
            }
            else
            {
                procedureName = "USP_RPT_STOCK_REGISTER_LOCATION";
                parameters["ReportType"] = reportType.ToString();
                parameters["UseLegacySnapshot"] = !useNewForRun;
            }

            var reportData = GetReportData(procedureName, parameters);
            if (UsesGrossProfitLayout && reportData is DataTable table && table.Columns.Contains("PURCHASEVALUE"))
                table.Columns.Remove("PURCHASEVALUE");

            return reportData;
        }
    }
}
