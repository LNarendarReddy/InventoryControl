using DataAccess;
using DevExpress.XtraEditors;
using System;
using System.Collections.Generic;

namespace NSRetail.ReportForms.Stock.TransactionReports
{
    public partial class ucPurchases : SearchCriteriaBase
    {
        public ucPurchases()
        {
            InitializeComponent();
            Dictionary<string, string> specificColumnHeaders = new Dictionary<string, string>()
            {
                { "TOTALCPEWOT", "Actual Purchase Value WOT" },
                { "TOTALTAX", "Total Tax" },
                { "TOTALCPWT", "Actual Purchase Value WT" },
                { "COSTPRICEWOT", "Cost Price WOT" },
                { "COSTPRICETAX", "Tax" },
                { "COSTPRICEWT", "Cost Price WT" },
                { "FINALPRICEWOTAX", "Final Price WOT" },
                { "FINALPRICE", "Final Price WT" },
                { "STOCKUNIT", "Stock Unit" },
                { "AVGCOSTPRICEWOT", "Average Cost Price WOT" },
                { "AVGCOSTPRICEWT", "Average Cost Price WT" },
                { "PURCHASECOSTVALUE", "Purchase Value at Avg Cost WOT" },
                { "PURCHASECOSTVALUEWT", "Purchase Value at Avg Cost WT" },
                { "PURCHASEQUANTITY", "Purchase Quantity" },
                { "GSTCODE", "GST Code" },
                { "SUPPLIERINVOICENO", "Invoice #" },
                { "DISCOUNTFLAT", "Discount flat" },
                { "DISCOUNTPERCENTAGE", "Discount %" },
                { "SCHEMEFLAT", "Scheme flat" },
                { "SCHEMEPERCENTAGE", "Scheme %" },
                { "BRANDNAME", "Brand" },
                { "MANUFACTURERNAME", "Manufacturer" },
                { "GSTIN", "Supplier GSTIN" },
                { "RECEIVINGBRANCH", "Receiving Branch" }
            };

            IncludeSettingsCollection = new List<IncludeSettings>()
            {
                new IncludeSettings("Date", "IncludeDate", new List<string>{ "PERIODOCITY" },true)
                , new IncludeSettings("Item details", "IncludeItem", new List<string>{ "SKUCODE", "ITEMNAME", "ITEMCODE", "MRP", "COSTPRICEWOT", "COSTPRICEWT", "COSTPRICETAX", "AVGCOSTPRICEWOT", "AVGCOSTPRICEWT" })
                , new IncludeSettings("Supplier", "IncludeSupplier", new List<string>{ "DEALERNAME", "SUPPLIERINVOICENO", "GSTIN" },true)
                , new IncludeSettings("Category", "IncludeCategory", new List<string>{ "CATEGORYNAME" })
                , new IncludeSettings("SubCategory", "IncludeSubCategory", new List<string>{ "SUBCATEGORYNAME" })
                , new IncludeSettings("Tax wise", "IncludeTax", new List<string>{ "GSTCODE" })
                , new IncludeSettings("Discount & scheme details", "IncludeDiscount", new List<string> { "DISCOUNTFLAT", "DISCOUNTPERCENTAGE", "SCHEMEFLAT", "SCHEMEPERCENTAGE" })
                , new IncludeSettings("Brand", "IncludeBrand", new List<string>{ "BRANDNAME" })
                , new IncludeSettings("Manufacturer", "IncludeManufacturer", new List<string>{ "MANUFACTURERNAME" })
                , new IncludeSettings("Receiving Branch", "IncludeReceivingBranch", new List<string>{ "RECEIVINGBRANCH" }, false)
            };

            MandatoryFields = new List<BaseEdit> { cmbPeriodicity, dtpFromDate, dtpToDate, cmbBranch, cmbCategory };
            NonSummableColumns = new List<string>
            {
                "COSTPRICEWOT", "COSTPRICEWT", "COSTPRICETAX", "MRP", "AVGCOSTPRICEWOT",
                "AVGCOSTPRICEWT", "DISCOUNTPERCENTAGE", "SCHEMEPERCENTAGE"
            };
            SetFocusControls(cmbPeriodicity, cmbItemCode, specificColumnHeaders);
        }

        private void ucPurchases_Load(object sender, EventArgs e)
        {
            dtpFromDate.EditValue = DateTime.Now.AddDays(-7);
            dtpToDate.EditValue = DateTime.Now;

            MasterRepository masterRepo = new MasterRepository();

            cmbSupplier.Properties.DataSource = masterRepo.GetDealer(true);
            cmbSupplier.Properties.ValueMember = "DEALERID";
            cmbSupplier.Properties.DisplayMember = "DEALERNAME";
            cmbSupplier.EditValue = 0;

            SetPeriodicty(cmbPeriodicity, dtpFromDate, dtpToDate, true);            
        }

        public override void ControlBoundCompleted()
        {
            // Purchases include every active receiving location, including WH and DW.
            cmbBranch.Properties.DataSource = Utility.GetBranchList();
            cmbBranch.CheckAll();

            cmbCategory.Properties.DataSource = Utility.CategoryID == 13
                ? Utility.GetCategoryListExceptAll()
                : Utility.GetCategoryListFilteredByUser();
            cmbCategory.CheckAll();
        }

        public override bool ValidateMandatoryFields()
        {
            if (!base.ValidateMandatoryFields()) return false;
            if (dtpFromDate.DateTime.Date <= dtpToDate.DateTime.Date) return true;

            XtraMessageBox.Show("From Date must be on or before To Date.", "Purchases");
            dtpFromDate.Focus();
            return false;
        }

        public override object GetData()
        {
            int rowhandle = searchLookUpEdit1View.LocateByValue("ITEMCODEID", cmbItemCode.EditValue);
            Dictionary<string, object> parameters = new Dictionary<string, object>
            {
                { "DealerID", cmbSupplier.EditValue }
                , { "FromDate", dtpFromDate.EditValue }
                , { "ToDate", dtpToDate.EditValue }
                , { "Periodicity", cmbPeriodicity.EditValue }
                , { "ITEMID", rowhandle < 0 ? 0 : searchLookUpEdit1View.GetRowCellValue(rowhandle, "ITEMID")}
                , { "CategoryID", cmbCategory.EditValue }
                , { "BranchID", cmbBranch.EditValue }
            };

            return GetReportData("USP_RPT_PURCHASES", parameters);
        }
    }
}
