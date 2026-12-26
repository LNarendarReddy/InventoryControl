using DevExpress.XtraEditors;
using System;
using System.Collections.Generic;

namespace NSRetail.ReportForms.Stock.TransactionReports
{
    public partial class ucStockAdjustment : SearchCriteriaBase
    {
        public ucStockAdjustment()
        {
            InitializeComponent();

            Dictionary<string, string> specificColumnHeaders = new Dictionary<string, string>()
            {
                { "PERIODOCITY", "Adjustment Date" },
                { "NOCOSTLINES", "Lines Without Avg Cost" },
                { "TOTALCPEWOT", "Total CP WOT" },
                { "TOTALCPWT", "Total CP WT" },
                { "TOTALCPTAX", "Total CP TAX" },
                { "CREATEDBY", "Created By" },
                { "PREVQUANTITY", "Prev. Qty" },
                { "ADJQUANTITY", "Adjusted Qty" },
                { "AFTERQUANTITY", "After Adjustment Qty" },
                { "CURQUANTITY", "Current Qty" },
                { "CREATETIME", "Created Time" },
                { "STOCKADJUSTMENTTYPE", "Stock Adj. type" },
                { "DESCRIPTION", "Stock Adj. description" },
                { "GSTCODE", "GST Code" },
                { "BRANDNAME", "Brand" },
                { "MANUFACTURERNAME", "Manufacturer" }
            };

            IncludeSettingsCollection = new List<IncludeSettings>()
            {
                new IncludeSettings("Date", "IncludeDate", new List<string>{ "PERIODOCITY" },true)
                , new IncludeSettings("Time", "IncludeTime", new List<string>{ "CREATETIME" })
                , new IncludeSettings("Item details", "IncludeItem", new List<string>{ 
                    "SKUCODE", "ITEMNAME", "ITEMCODE", "MRP", "SALEPRICE", "GSTCODE",
                    "AVGCOSTPRICEWOT", "AVGCOSTPRICEWT", "AVGCOSTPRICETAX"
                    , "PREVQUANTITY", "AFTERQUANTITY", "CURQUANTITY" }, true)
                , new IncludeSettings("Branch", "IncludeBranch", new List<string>{ "BRANCHNAME" },true)
                , new IncludeSettings("Category", "IncludeCategory", new List<string>{ "CATEGORYNAME" })
                , new IncludeSettings("SubCategory", "IncludeSubCategory", new List<string>{ "SUBCATEGORYNAME" })
                , new IncludeSettings("Created-By", "IncludeCreatedBy", new List<string>{ "CREATEDBY" })
                , new IncludeSettings("Stock Adj. type & Description", "IncludeDescription", new List<string>{ "STOCKADJUSTMENTTYPE", "DESCRIPTION" })
                , new IncludeSettings("Brand", "IncludeBrand", new List<string>{ "BRANDNAME" })
                , new IncludeSettings("Manufacturer", "IncludeManufacturer", new List<string>{ "MANUFACTURERNAME" })
            };

            MandatoryFields = new List<BaseEdit> { cmbBranch, cmbCategory, dtpFromDate, dtpToDate };
            NonSummableColumns = new[] { "MRP", "SALEPRICE", "AVGCOSTPRICEWOT", "AVGCOSTPRICEWT", "AVGCOSTPRICETAX" };
            SetFocusControls(cmbBranch, dtpToDate, specificColumnHeaders);
        }

        public override bool ValidateMandatoryFields()
        {
            if (!base.ValidateMandatoryFields()) return false;
            if (dtpFromDate.DateTime.Date <= dtpToDate.DateTime.Date) return true;
            XtraMessageBox.Show("From Date must be on or before To Date.", "Stock Adjustments");
            dtpFromDate.Focus();
            return false;
        }

        private void ucStockAdjustment_Load(object sender, EventArgs e)
        {
            sluItemCode.Properties.DataSource = Utility.GetItemCodeList();
            sluItemCode.Properties.ValueMember = "ITEMCODEID";
            sluItemCode.Properties.DisplayMember = "ITEMNAME";

            dtpFromDate.EditValue = DateTime.Now.AddDays(-7);
            dtpToDate.EditValue = DateTime.Now;
        }
        public override object GetData()
        {
            Dictionary<string, object> parameters = new Dictionary<string, object>
            {
                { "BranchID", cmbBranch.EditValue }
                , { "ItemCodeID", sluItemCode.EditValue }
                , { "FromDate", dtpFromDate.EditValue }
                , { "ToDate", dtpToDate.EditValue }
                , { "CategoryID", cmbCategory.EditValue }
            };
            return GetReportData("USP_RPT_STOCKADJUSTMENT", parameters);
        }
    }
}
