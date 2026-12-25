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
                new IncludeSettings("Category & Sub category", "IncludeCategory",
                    new List<string> { "CATEGORYNAME", "SUBCATEGORYNAME" }, false),
                new IncludeSettings("Classification & Sub classification", "IncludeClassification",
                    new List<string> { "CLASSIFICATIONNAME", "SUBCLASSIFICATIONNAME" }, false),
                new IncludeSettings("Brand & Manufacturer", "IncludeBrand",
                    new List<string> { "BRANDNAME", "MANUFACTURERNAME" }, false),
                new IncludeSettings("Closing Stock As On Date and Reconciliation", "IncludeClosingSnapshot",
                    new List<string> { "CLOSINGQUANTITY", "RECONCILIATIONQUANTITY" }, false)
            };

            ApplyReportLayout();
        }

        private void ApplyReportLayout()
        {
            var columnHeaders = new Dictionary<string, string>
            {
                { "CATEGORYNAME", "Category" },
                { "SUBCATEGORYNAME", "Sub category" },
                { "CLASSIFICATIONNAME", "Classification" },
                { "SUBCLASSIFICATIONNAME", "Sub classification" },
                { "BRANDNAME", "Brand" },
                { "MANUFACTURERNAME", "Manufacturer" },
                { "HSNCODE", "HSN Code" },
                { "GSTCODE", "GST Rate" },
                { "STOCKUNIT", "Stock Unit" },
                { "OPENINGQUANTITY", "Opening Quantity" },
                { "OPENINGVALUE", "Opening Value" },
                { "PURCHASEQUANTITY", "Purchase Quantity" },
                { "PURCHASECOSTVALUE", "Purchase Value" },
                { "DISPATCHINQUANTITY", reportType == 'B' ? "Dispatch Quantity" : "Dispatch In Quantity" },
                { "DISPATCHINVALUE", reportType == 'B' ? "Dispatch Value" : "Dispatch In Value" },
                { "DISPATCHOUTQUANTITY", "Dispatch Out Quantity" },
                { "DISPATCHOUTVALUE", "Dispatch Out Value" },
                { "SALEQUANTITY", "Sale Quantity" },
                { "SALECOSTVALUE", "Sale Value" },
                { "SALEVALUE", "Billed Sales Value" },
                { "CUSTOMERRETURNQUANTITY", "Customer Return Quantity" },
                { "CUSTOMERRETURNVALUE", "Customer Return Value" },
                { "BRANCHRETURNQUANTITY", reportType == 'B' ? "Branch Return Quantity" : "Branch Return In Quantity" },
                { "BRANCHRETURNVALUE", reportType == 'B' ? "Branch Return Value" : "Branch Return In Value" },
                { "SUPPLIERRETURNQUANTITY", "Supplier Return Quantity" },
                { "SUPPLIERRETURNVALUE", "Supplier Return Value" },
                { "STOCKADJUSTMENTQUANTITY", "Stock Adjustment Quantity" },
                { "STOCKADJUSTMENTVALUE", "Stock Adjustment Value" },
                { "CALCULATEDCLOSINGQUANTITY", "Closing Quantity" },
                { "CLOSINGQUANTITY", "Closing Quantity (As On Date)" },
                { "RECONCILIATIONQUANTITY", "Reconciliation Quantity (+/-)" },
                { "CLOSINGVALUE", "Closing Value" },
                { "NETSALEQUANTITY", "Actual Sales Quantity" },
                { "NETSALEVALUEWOT", "Actual Sales Value" },
                { "NETCOSTVALUEWOT", "Cost of Actual Sales" },
                { "GROSSPROFIT", "Gross Profit" },
                { "GROSSMARGINPERCENT", "Gross Margin %" }
            };

            var hidden = new List<string> { "HSNCODE", "GSTCODE" };
            if (reportType == 'B')
                hidden.AddRange(new[] { "DISPATCHOUTQUANTITY", "DISPATCHOUTVALUE" });
            HiddenColumns = hidden;
            NonSummableColumns = new List<string> { "GROSSMARGINPERCENT" };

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
                return true;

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
                procedureName = "USP_RPT_STOCK_REGISTER_BRANCH_V2";
                parameters["BranchID"] = cmbBranch.EditValue;
            }
            else
            {
                procedureName = "USP_RPT_STOCK_REGISTER_LOCATION_V2";
                parameters["ReportType"] = reportType.ToString();
            }

            var reportData = GetReportData(procedureName, parameters);
            if (reportData is DataTable table && table.Columns.Contains("PURCHASEVALUE"))
                table.Columns.Remove("PURCHASEVALUE");

            return reportData;
        }
    }
}
