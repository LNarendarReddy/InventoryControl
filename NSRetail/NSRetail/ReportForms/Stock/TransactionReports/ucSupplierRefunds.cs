using DevExpress.XtraEditors;
using System;
using System.Collections.Generic;
using System.Data;

namespace NSRetail.ReportForms.Stock.TransactionReports
{
    public partial class ucSupplierRefunds : SearchCriteriaBase
    {
        public ucSupplierRefunds()
        {
            InitializeComponent();
            Dictionary<string, string> specificColumnHeaders = new Dictionary<string, string>()
            {
                { "SourceBranch", "Source Branch" },
                { "PERIODOCITY", "Debit Note Period" },
                { "SUPPLIERRETURNSNO", "Debit Note #" },
                { "STOCKUNIT", "Stock Unit" },
                { "QUANTITY", "Refund Quantity" },
                { "COSTPRICEWOT", "Actual Cost WOT" },
                { "COSTPRICEWT", "Actual Cost WT" },
                { "COSTPRICETAX", "Cost Tax" },
                { "TOTALCPWOT", "Actual Refund Value WOT" },
                { "TOTALCPWT", "Actual Refund Value WT" },
                { "TOTALCPTAX", "Actual Refund Tax" },
                { "STOCKVALUEWOT", "Stock Value at Avg Cost WOT" },
                { "STOCKVALUEWT", "Stock Value at Avg Cost WT" },
                { "CREATEDBY", "Refund By" },
                { "CREATEDDATE", "Refund Date" },
                { "BRANDNAME", "Brand" },
                { "MANUFACTURERNAME", "Manufacturer" },
            };

            IncludeSettingsCollection = new List<IncludeSettings>()
            {
                new IncludeSettings("Date", "IncludeDate", new List<string>{ "PERIODOCITY" }, true)

                , new IncludeSettings("Item details", "IncludeItem", new List<string>{
                    "SKUCODE", "VENDORSKUCODE", "ITEMNAME", "ITEMCODE", "HSNCODE", "MRP", "GSTCODE",
                    "COSTPRICEWOT", "COSTPRICEWT", "COSTPRICETAX" })

                , new IncludeSettings("Category", "IncludeCategory", new List<string>{ "CATEGORYNAME" })

                , new IncludeSettings("SubCategory", "IncludeSubCategory", new List<string>{ "SUBCATEGORYNAME" })

                , new IncludeSettings("Brand", "IncludeBrand", new List<string>{ "BRANDNAME" })

                , new IncludeSettings("Manufacturer", "IncludeManufacturer", new List<string>{ "MANUFACTURERNAME" })

                , new IncludeSettings("Return Number", "IncludeRefundNumber", new List<string> { "SUPPLIERRETURNSNO" })
                
                , new IncludeSettings("Supplier", "IncludeSupplier", new List<string> { "SupplierName" })

                , new IncludeSettings("User Details", "IncludeUserDetails", new List<string> { "CreatedBy", "CreatedDate" })

            };

            MandatoryFields = new List<BaseEdit> { cmbBranch, cmbPeriodicity, dtpFromDate, dtpToDate, cmbReportMode };
            NonSummableColumns = new[] { "MRP", "COSTPRICEWOT", "COSTPRICEWT", "COSTPRICETAX", "SUPPLIERRETURNSNO" };
            SetFocusControls(cmbPeriodicity, cmbItemCode, specificColumnHeaders);
        }

        private void ucSupplierRefunds_Load(object sender, EventArgs e)
        {
            dtpFromDate.EditValue = DateTime.Now.AddDays(-7);
            dtpToDate.EditValue = DateTime.Now;

            cmbReportMode.Properties.DataSource = GetSupplierReturnType();
            cmbReportMode.Properties.DisplayMember = "Text";
            cmbReportMode.Properties.ValueMember = "Value";
            cmbReportMode.EditValue = 2;

            SetPeriodicty(cmbPeriodicity, dtpFromDate, dtpToDate, true);


        }

        private DataTable GetSupplierReturnType()
        {
            DataTable dt = new DataTable();

            dt.Columns.Add("Value", typeof(int));
            dt.Columns.Add("Text", typeof(string));

            dt.Rows.Add(2, "All posted returns (Stock Register)");
            dt.Rows.Add(0, "Supplier returns only");
            dt.Rows.Add(1, "Write-off/Nullify Only");

            return dt;
        }

        public override void ControlBoundCompleted()
        {
            cmbBranch.Properties.DataSource = Utility.GetBranchList();
            cmbBranch.CheckAll();
        }

        public override bool ValidateMandatoryFields()
        {
            if (!base.ValidateMandatoryFields()) return false;
            if (dtpFromDate.DateTime.Date <= dtpToDate.DateTime.Date) return true;
            XtraMessageBox.Show("From Date must be on or before To Date.", "Supplier Refunds");
            dtpFromDate.Focus();
            return false;
        }

        public override object GetData()
        {
            int rowhandle = searchLookUpEdit1View.LocateByValue("ITEMCODEID", cmbItemCode.EditValue);
            object itemId = searchLookUpEdit1View.GetRowCellValue(rowhandle, "ITEMID");
            Dictionary<string, object> parameters = new Dictionary<string, object>
            {
                { "FromDate", dtpFromDate.EditValue }
                , { "ToDate", dtpToDate.EditValue }
                , { "BranchID", cmbBranch.EditValue }
                , { "Periodicity", cmbPeriodicity.EditValue }
                , { "ITEMID", rowhandle < 0 || itemId == null ? 0 : itemId }
                , { "ReportMode", cmbReportMode.EditValue}
            };

            return GetReportData("USP_RPT_SUPPLIER_RETURNS_REGISTER", parameters);
        }
    }
}
