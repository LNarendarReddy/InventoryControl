using DevExpress.XtraEditors;
using System.Data;
using System;
using System.Collections.Generic;

namespace NSRetail.ReportForms.Stock.TransactionReports
{
    public partial class ucBRefundWHReciept : SearchCriteriaBase
    {
        public ucBRefundWHReciept()
        {
            InitializeComponent();
            Dictionary<string, string> specificColumnHeaders = new Dictionary<string, string>()
            {
                { "PERIODOCITY", "Acceptance Period" },
                { "ReceivingBranch", "Destination" },
                { "SourceBranch", "Source Branch" },
                { "STOCKUNIT", "Stock Unit" },
                { "QUANTITY", "Received Quantity" },
                { "ORIGINALSKU", "Original SKU" },
                { "ORIGINALITEM", "Original Item" },
                { "ORIGINALITEMCODE", "Original Item Code" },
                { "ORIGINALQUANTITY", "Original Quantity" },
                { "ORIGINALUNIT", "Original Unit" },
                { "COSTPRICEWOT", "Average Cost WOT" },
                { "COSTPRICEWT", "Average Cost WT" },
                { "COSTPRICETAX", "Cost Price Tax" },
                { "TOTALCPEWOT", "Total CP WOT" },
                { "TOTALCPWT", "Total CP WT" },
                { "TOTALCPTAX", "Total CP Tax" },
                { "BREFUNDNUMBER", "Branch Refund #" },
                { "REFUNDSTATUS", "Refund Status" },
                { "APPROVEDBY", "Approved by" },
                { "APPROVEDDATE", "Approved Date" },
                { "HSNCODE", "HSN Code" },
                { "TRAYNUMBER", "Tray #" },
                { "CUSTOMERNAME", "Customer Name" },
                { "CUSTOMERNUMBER", "Customer Phone #" },
                { "BRANDNAME", "Brand" },
                { "MANUFACTURERNAME", "Manufacturer" }
            };

            IncludeSettingsCollection = new List<IncludeSettings>()
            {
                new IncludeSettings("Date", "IncludeDate", new List<string>{ "PERIODOCITY" }, true)

                , new IncludeSettings("Item details", "IncludeItem", new List<string>{
                    "SKUCODE", "VENDORSKUCODE", "ITEMNAME", "ITEMCODE", "HSNCODE", "MRP", "GSTCODE",
                    "COSTPRICEWOT", "COSTPRICETAX", "COSTPRICEWT",
                    "APPROVEDBY", "APPROVEDDATE" })
                , new IncludeSettings("Original refund item", "IncludeOriginalItem", new List<string>{
                    "ORIGINALSKU", "ORIGINALITEM", "ORIGINALITEMCODE", "ORIGINALQUANTITY", "ORIGINALUNIT" })
                , new IncludeSettings("Tray Number", "IncludeTrayNumber", new List<string>{ "TRAYNUMBER" })

                , new IncludeSettings("Source Branch", "IncludeBranch", new List<string>{ "SourceBranch" }, true)

                , new IncludeSettings("Category", "IncludeCategory", new List<string>{ "CATEGORYNAME" })

                , new IncludeSettings("SubCategory", "IncludeSubCategory", new List<string>{ "SUBCATEGORYNAME" })

                , new IncludeSettings("Brand", "IncludeBrand", new List<string>{ "BRANDNAME" })

                , new IncludeSettings("Manufacturer", "IncludeManufacturer", new List<string>{ "MANUFACTURERNAME" })

                , new IncludeSettings("Reason", "IncludeReason", new List<string> { "Reason" }, true)

                , new IncludeSettings("Refund Number", "IncludeRefundNumber", new List<string> { "BREFUNDNUMBER" })
            };

            MandatoryFields = new List<BaseEdit> { cmbBranch, cmbDestinationBranch, cmbCategory, cmbPeriodicity, dtpFromDate, dtpToDate };
            NonSummableColumns = new[] { "MRP", "COSTPRICEWOT", "COSTPRICEWT", "COSTPRICETAX", "TRAYNUMBER" };
            SetFocusControls(cmbPeriodicity, cmbItemCode, specificColumnHeaders);
        }

        private void ucBRefundWHReciept_Load(object sender, EventArgs e)
        {
            dtpFromDate.EditValue = DateTime.Now.AddDays(-7);
            dtpToDate.EditValue = DateTime.Now;

            SetPeriodicty(cmbPeriodicity, dtpFromDate, dtpToDate, true);
        }

        public override void ControlBoundCompleted()
        {
            var active = Utility.GetBranchList();
            cmbBranch.Properties.DataSource = active;
            cmbBranch.CheckAll();
            cmbDestinationBranch.Properties.DataSource = new DataView(active) { RowFilter = "BRANCHID IN (45, 100)" }.ToTable();
            cmbDestinationBranch.CheckAll();
            cmbCategory.Properties.DataSource = Utility.CategoryID == 13
                ? Utility.GetCategoryListExceptAll()
                : Utility.GetCategoryListFilteredByUser();
            cmbCategory.CheckAll();
        }

        public override bool ValidateMandatoryFields()
        {
            if (!base.ValidateMandatoryFields()) return false;
            if (dtpFromDate.DateTime.Date <= dtpToDate.DateTime.Date) return true;
            XtraMessageBox.Show("From Date must be on or before To Date.", "Branch Refund Receipts");
            dtpFromDate.Focus();
            return false;
        }

        public override object GetData()
        {
            int rowhandle = searchLookUpEdit1View.LocateByValue("ITEMCODEID", cmbItemCode.EditValue);
            object itemId = searchLookUpEdit1View.GetRowCellValue(rowhandle, "ITEMID");
            Dictionary<string, object> parameters = new Dictionary<string, object>
            {
                { "BranchID", cmbBranch.EditValue }
                , { "DestinationBranchID", cmbDestinationBranch.EditValue }
                , { "FromDate", dtpFromDate.EditValue }
                , { "ToDate", dtpToDate.EditValue }
                , { "Periodicity", cmbPeriodicity.EditValue }
                , { "ITEMID", rowhandle < 0 || itemId == null ? 0 : itemId }
                , { "CategoryID", cmbCategory.EditValue }
            };

            return GetReportData("USP_RPT_WAREHOUSE_BREFUND_RECEIPT", parameters);
        }
    }
}
