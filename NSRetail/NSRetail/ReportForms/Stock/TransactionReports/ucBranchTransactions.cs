using DataAccess;
using System;
using System.Collections.Generic;
using System.Data;

namespace NSRetail.ReportForms.Stock.TransactionReports
{
    public partial class ucBranchTransactions : SearchCriteriaBase
    {
        private string ReportType = string.Empty;
        private Dictionary<string, string> procedures = new Dictionary<string, string>()
        {
            { "D","USP_RPT_DISPATCH"}
            ,{ "B","USP_RPT_STORE_BREFUND_REGISTER"}
            ,{ "C","USP_RPT_CREFUND"}
            ,{ "I","USP_RPT_STORE_STOCK_INWARD"}
        };
        public ucBranchTransactions(string _ReportType)
        {
            ReportType = _ReportType;
            InitializeComponent();
            if (ReportType == "I")
            {
                ConfigureStoreStockInward();
                return;
            }

            Dictionary<string, string> specificColumnHeaders = new Dictionary<string, string>()
            {
                { "COSTPRICEWOT", "Cost Price WOT" },
                { "COSTPRICEWT", "Cost Price WT" },
                { "COSTPRICETAX", "cost Price Tax" },
                { "SALEPRICEWOT", "Sale Price WOT" },
                { "SALEPRICEWT", "Sale Price WT" },
                { "SALEPRICETAX", "Sale Price TAX" },
                { "TOTALCPEWOT", "Total CP WOT" },
                { "TOTALCPWT", "Total CP WT" },
                { "TOTALCPTAX", "Total CP TAX" },
                { "TOTALSPWOT", "Total SP WOT" },
                { "TOTALSPWT", "Total SP WT" },
                { "TOTALSPTAX", "Total SP TAX" }, 
                { "BREFUNDNUMBER", "Branch Refund #" },
                { "REFUNDSTATUS", "Refund Status" },
                { "APPROVEDBY", "Approved by" },
                { "APPROVEDDATE", "Approved Date" },
                { "HSNCODE", "HSN Code" },
                { "TRAYNUMBER", "Tray #" },
                { "CUSTOMERNAME", "Customer Name" },
                { "CUSTOMERNUMBER", "Customer Phone #" },
                { "BRANDNAME", "Brand" },
                { "MANUFACTURERNAME", "Manufacturer" },
                { "DISPATCHNUMBER", "Dispatch #" }
            };

            IncludeSettingsCollection = new List<IncludeSettings>()
            {
                new IncludeSettings("Date", "IncludeDate", new List<string>{ "PERIODOCITY" },true)
                , new IncludeSettings("Item details", "IncludeItem", new List<string>{ "SKUCODE", "ITEMNAME", "ITEMCODE", "MRP",
                    "COSTPRICEWOT", "COSTPRICEWT", "COSTPRICETAX", "SALEPRICEWOT", "SALEPRICEWT", "SALEPRICETAX", "QUANTITY",
                "REFUNDSTATUS", "APPROVEDBY", "APPROVEDDATE", "GSTCODE", "HSNCODE" })
                , new IncludeSettings("Branch", "IncludeBranch", new List<string>{ "BRANCHNAME" },true)
                , new IncludeSettings("Category", "IncludeCategory", new List<string>{ "CATEGORYNAME" })
                , new IncludeSettings("SubCategory", "IncludeSubCategory", new List<string>{ "SUBCATEGORYNAME" })
                , new IncludeSettings("Brand", "IncludeBrand", new List<string>{ "BRANDNAME" })
                , new IncludeSettings("SubManufacturer", "IncludeManufacturer", new List<string>{ "MANUFACTURERNAME" })
            };

            if (ReportType == "B")
            {
                IncludeSettingsCollection.Add(new IncludeSettings("Reason", "IncludeReason", new List<string> { "Reason", "DestinationBranch" }));
                IncludeSettingsCollection.Add(new IncludeSettings("Refund Number", "IncludeRefundNumber", new List<string> { "BREFUNDNUMBER" }));
                IncludeSettingsCollection.Add(new IncludeSettings("Description", "IncludeDescription", new List<string> { "Description" }, false));
            }

            if (ReportType != "C")
            {
                IncludeSettingsCollection.Add(new IncludeSettings("Tray Number", "IncludeTrayNumber", new List<string> { "TRAYNUMBER" }));                
            }

            if (ReportType == "C")
            {
                IncludeSettingsCollection.Add(new IncludeSettings("Customer & Bill details", "IncludeCustomerDetails"
                    , new List<string> { "CUSTOMERNAME", "CUSTOMERNUMBER", "BILLNUMBER" }));
            }

            if (ReportType == "D")
            {
                IncludeSettingsCollection.Add(new IncludeSettings("Dispatch #", "IncludeDispatchNumber", new List<string> { "DISPATCHNUMBER" }));
            }

            SetFocusControls(cmbPeriodicity,  cmbItemCode, specificColumnHeaders);

            switch(_ReportType)
            {
                case "D":
                case "B":
                    break;
            }
        }

        private void ConfigureStoreStockInward()
        {
            var headers = new Dictionary<string, string>
            {
                { "PERIODOCITY", "Period" },
                { "RECEIVINGBRANCH", "Receiving Branch" },
                { "MOVEMENTTYPE", "Movement Type" },
                { "SOURCE", "Source" },
                { "DOCUMENTNUMBER", "Document Number" },
                { "COSTPRICEWOT", "Cost Price WOT" },
                { "COSTPRICEWT", "Cost Price WT" },
                { "COSTPRICETAX", "Tax" },
                { "TOTALCOSTWOT", "Total Cost Without Tax" },
                { "TOTALCOSTWT", "Total Cost With Tax" },
                { "TOTALTAX", "Total Tax" },
                { "DISCOUNTFLAT", "Discount Flat" },
                { "DISCOUNTPERCENTAGE", "Discount %" },
                { "SCHEMEFLAT", "Scheme Flat" },
                { "SCHEMEPERCENTAGE", "Scheme %" },
                { "TRAYNUMBER", "Tray #" }
            };

            IncludeSettingsCollection = new List<IncludeSettings>
            {
                new IncludeSettings("Date", "IncludeDate", new List<string> { "PERIODOCITY" }, true),
                new IncludeSettings("Item details", "IncludeItem", new List<string>
                    { "SKUCODE", "ITEMNAME", "ITEMCODE", "MRP", "COSTPRICEWOT", "COSTPRICEWT", "COSTPRICETAX", "QUANTITY" }),
                new IncludeSettings("Source", "IncludeSource", new List<string> { "SOURCE" }),
                new IncludeSettings("Document Number", "IncludeDocumentNumber", new List<string> { "DOCUMENTNUMBER" }),
                new IncludeSettings("Category", "IncludeCategory", new List<string> { "CATEGORYNAME" }),
                new IncludeSettings("Subcategory", "IncludeSubCategory", new List<string> { "SUBCATEGORYNAME" }),
                new IncludeSettings("Tax wise", "IncludeTax", new List<string> { "GSTCODE" }),
                new IncludeSettings("Discount & scheme details", "IncludeDiscount", new List<string>
                    { "DISCOUNTFLAT", "DISCOUNTPERCENTAGE", "SCHEMEFLAT", "SCHEMEPERCENTAGE" }),
                new IncludeSettings("Brand", "IncludeBrand", new List<string> { "BRANDNAME" }),
                new IncludeSettings("Manufacturer", "IncludeManufacturer", new List<string> { "MANUFACTURERNAME" }),
                new IncludeSettings("Tray Number", "IncludeTrayNumber", new List<string> { "TRAYNUMBER" })
            };

            MandatoryFields = new List<DevExpress.XtraEditors.BaseEdit>
                { cmbBranch, dtpFromDate, dtpToDate, cmbPeriodicity, cmbCategory };
            SetFocusControls(cmbPeriodicity, cmbItemCode, headers);
        }

        public override void ControlBoundCompleted()
        {
            if (ReportType != "I") return;

            var stores = new DataView(Utility.GetBranchList())
            {
                RowFilter = "ISWAREHOUSE = false AND BRANCHID NOT IN (45, " + string.Join(", ", excludedBranches) + ")"
            };
            cmbBranch.Properties.DataSource = stores.ToTable();
            cmbBranch.CheckAll();
        }

        private void ucDispatches_Load(object sender, EventArgs e)
        {
            dtpFromDate.EditValue = DateTime.Now.AddDays(-7);
            dtpToDate.EditValue = DateTime.Now;

            SetPeriodicty(cmbPeriodicity, dtpFromDate, dtpToDate, true);
        }
        public override object GetData()
        {
            int rowhandle = searchLookUpEdit1View.LocateByValue("ITEMCODEID", cmbItemCode.EditValue);
            object itemId = searchLookUpEdit1View.GetRowCellValue(rowhandle, "ITEMID");
            Dictionary<string, object> parameters = new Dictionary<string, object>
            {
                { "BranchID", cmbBranch.EditValue }
                , { "FromDate", dtpFromDate.EditValue }
                , { "ToDate", dtpToDate.EditValue }
                , { "Periodicity", cmbPeriodicity.EditValue }
                , { "ITEMID", ReportType == "I" && itemId == null ? 0 : itemId }
                , { "CategoryID", cmbCategory.EditValue }
            };

            return GetReportData(procedures[ReportType], parameters);
        }
    }
}
