using DevExpress.XtraEditors;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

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
            if (ReportType != "C")
            {
                closureMode.Visible = false;
                Height -= closureMode.Height;
            }
            else
            {
                closureMode.Bind("Refunds", dtpFromDate, dtpToDate, cmbPeriodicity,
                    () => { if (ResultGrid != null) ResultGrid.DataSource = null; });
                MandatoryFields = new List<BaseEdit> { cmbBranch, cmbCategory, cmbPeriodicity, dtpFromDate, dtpToDate };
                NonSummableColumns = new[] { "MRP", "COSTPRICEWOT", "COSTPRICEWT", "COSTPRICETAX",
                    "SALEPRICEWOT", "SALEPRICEWT", "SALEPRICETAX" };
            }
            if (ReportType != "D")
            {
                dispatchPanel.Visible = false;
                Height -= dispatchPanel.Height;
            }
            if (ReportType == "D" || ReportType == "I")
            {
                layoutControlItem2.Text = "To Branch";
                MandatoryFields = new List<BaseEdit>
                    { cmbFromBranch, cmbBranch, dtpFromDate, dtpToDate, cmbPeriodicity, cmbCategory };
                NonSummableColumns = new List<string>
                {
                    "MRP", "COSTPRICEWOT", "COSTPRICEWT", "COSTPRICETAX", "AVGCOSTPRICEWOT", "AVGCOSTPRICEWT",
                    "Avg. CP WOT", "Avg. CP WT", "Avg. CP Tax", "SALEPRICEWOT", "SALEPRICEWT", "SALEPRICETAX",
                    "DISCOUNTPERCENTAGE", "SCHEMEPERCENTAGE", "TRAYNUMBER"
                };
                if (ReportType == "I") ConfigureStoreStockInward();
                else
                {
                    ConfigureDispatches();
                    UpdateDispatchHint();
                }
                return;
            }

            layoutOrigin.Visibility = DevExpress.XtraLayout.Utils.LayoutVisibility.Never;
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
                MandatoryFields = new List<BaseEdit> { cmbBranch, cmbCategory, cmbPeriodicity, dtpFromDate, dtpToDate };
                NonSummableColumns = new[] { "MRP", "COSTPRICEWOT", "COSTPRICEWT", "COSTPRICETAX", "TRAYNUMBER" };
                specificColumnHeaders["BRANCHNAME"] = "Source Branch";
                specificColumnHeaders["DestinationBranch"] = "Destination";
                specificColumnHeaders["STOCKUNIT"] = "Stock Unit";
                specificColumnHeaders["QUANTITY"] = "Refund Quantity";
                specificColumnHeaders["PERIODOCITY"] = "Submission Period";
                specificColumnHeaders["COSTPRICEWOT"] = "Average Cost WOT";
                specificColumnHeaders["COSTPRICEWT"] = "Average Cost WT";
                var details = IncludeSettingsCollection.First(x => x.ParameterName == "IncludeItem").RelatedColumns;
                details.Remove("QUANTITY");
                details.Add("VENDORSKUCODE");
                IncludeSettingsCollection.Add(new IncludeSettings("Reason", "IncludeReason", new List<string> { "Reason" }));
                IncludeSettingsCollection.Add(new IncludeSettings("Destination", "IncludeDestination", new List<string> { "DestinationBranch" }));
                IncludeSettingsCollection.Add(new IncludeSettings("Refund Number", "IncludeRefundNumber", new List<string> { "BREFUNDNUMBER" }));
                IncludeSettingsCollection.Add(new IncludeSettings("Description", "IncludeDescription", new List<string> { "Description" }, false));
            }

            if (ReportType != "C")
            {
                IncludeSettingsCollection.Add(new IncludeSettings("Tray Number", "IncludeTrayNumber", new List<string> { "TRAYNUMBER" }));                
            }

            if (ReportType == "C")
            {
                specificColumnHeaders["QUANTITY"] = "Refund Quantity";
                specificColumnHeaders["TOTALSPWOT"] = "Refund Value WOT";
                specificColumnHeaders["TOTALSPWT"] = "Refund Value WT";
                specificColumnHeaders["TOTALSPTAX"] = "Refund Tax";
                specificColumnHeaders["COSTPRICEWOT"] = "Average Cost WOT";
                specificColumnHeaders["COSTPRICEWT"] = "Average Cost WT";
                IncludeSettingsCollection.Add(new IncludeSettings("Customer & Bill details", "IncludeCustomerDetails"
                    , new List<string> { "CUSTOMERNAME", "CUSTOMERNUMBER", "BILLNUMBER" }));
            }

            SetFocusControls(cmbPeriodicity, cmbItemCode, specificColumnHeaders);
        }

        private void ConfigureDispatches()
        {
            var headers = new Dictionary<string, string>
            {
                { "PERIODOCITY", "Period" }, { "BRANCHNAME", "To Branch" }, { "FROMBRANCH", "From Branch" },
                { "DISPATCHNUMBER", "Dispatch #" }, { "TRAYNUMBER", "Tray #" }, { "STOCKUNIT", "Stock Unit" },
                { "BRANDNAME", "Brand" }, { "MANUFACTURERNAME", "Manufacturer" },
                { "SALEPRICEWOT", "Sale Price WOT" }, { "SALEPRICEWT", "Sale Price WT" }, { "SALEPRICETAX", "Sale Price Tax" },
                { "TOTALSPWOT", "Total SP WOT" }, { "TOTALSPWT", "Total SP WT" }, { "TOTALSPTAX", "Total SP Tax" }
            };
            IncludeSettingsCollection = new List<IncludeSettings>
            {
                new IncludeSettings("Date", "IncludeDate", new List<string> { "PERIODOCITY" }, true),
                new IncludeSettings("From Branch", "IncludeFromBranch", new List<string> { "FROMBRANCH" }, true),
                new IncludeSettings("To Branch", "IncludeBranch", new List<string> { "BRANCHNAME" }, true),
                new IncludeSettings("Item details", "IncludeItem", new List<string>
                    { "SKUCODE", "ITEMNAME", "ITEMCODE", "MRP", "GSTCODE", "Avg. CP WOT", "Avg. CP WT", "Avg. CP Tax",
                      "SALEPRICEWOT", "SALEPRICEWT", "SALEPRICETAX" }),
                new IncludeSettings("Category", "IncludeCategory", new List<string> { "CATEGORYNAME" }),
                new IncludeSettings("Subcategory", "IncludeSubCategory", new List<string> { "SUBCATEGORYNAME" }),
                new IncludeSettings("Brand", "IncludeBrand", new List<string> { "BRANDNAME" }),
                new IncludeSettings("Manufacturer", "IncludeManufacturer", new List<string> { "MANUFACTURERNAME" }),
                new IncludeSettings("Tray Number", "IncludeTrayNumber", new List<string> { "TRAYNUMBER" }),
                new IncludeSettings("Dispatch #", "IncludeDispatchNumber", new List<string> { "DISPATCHNUMBER" }),
                new IncludeSettings("Sale prices", "IncludeSalePrice", new List<string>
                    { "SALEPRICEWOT", "SALEPRICEWT", "SALEPRICETAX", "TOTALSPWOT", "TOTALSPWT", "TOTALSPTAX" })
            };
            SetFocusControls(cmbPeriodicity, cmbItemCode, headers);
        }

        private void ConfigureStoreStockInward()
        {
            var headers = new Dictionary<string, string>
            {
                { "PERIODOCITY", "Period" },
                { "RECEIVINGBRANCH", "To Branch" },
                { "STOCKUNIT", "Stock Unit" },
                { "PURCHASEVALUEWOT", "Actual Purchase Value WOT" },
                { "PURCHASEVALUEWT", "Actual Purchase Value WT" },
                { "AVGCOSTPRICEWOT", "Average Cost Price WOT" },
                { "AVGCOSTPRICEWT", "Average Cost Price WT" },
                { "STOCKVALUEWOT", "Stock Value at Avg Cost WOT" },
                { "STOCKVALUEWT", "Stock Value at Avg Cost WT" },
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
                    { "SKUCODE", "ITEMNAME", "ITEMCODE", "MRP", "COSTPRICEWOT", "COSTPRICEWT", "COSTPRICETAX", "AVGCOSTPRICEWOT", "AVGCOSTPRICEWT" }),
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

            // These legacy totals mix invoice values and dispatch costs.
            HiddenColumns = new[] { "TOTALCOSTWOT", "TOTALCOSTWT", "TOTALTAX" };
            SetFocusControls(cmbPeriodicity, cmbItemCode, headers);
        }

        public override void ControlBoundCompleted()
        {
            if (ReportType == "B")
            {
                BindDestinations(Utility.GetBranchList());
                BindCategories();
                return;
            }
            if (ReportType != "I" && ReportType != "D") return;

            var active = Utility.GetBranchList();
            var origins = new DataView(active);
            if (ReportType == "D") origins.RowFilter = "BRANCHID IN (45, 100)";
            var sources = origins.ToTable(false, "BRANCHID", "BRANCHNAME");
            if (ReportType == "I")
            {
                // -1 is the direct purchase source in USP_RPT_STORE_STOCK_INWARD.
                sources.Rows.Add(-1, "Direct supplier purchases");
                layoutOrigin.Text = "From";
            }
            cmbFromBranch.Properties.DataSource = sources;
            cmbFromBranch.CheckAll();

            BindDestinations(active);
            BindCategories();
        }

        private void BindCategories()
        {

            cmbCategory.Properties.DataSource = Utility.CategoryID == 13
                ? Utility.GetCategoryListExceptAll()
                : Utility.GetCategoryListFilteredByUser();
            cmbCategory.CheckAll();
        }

        private bool IsDispatchIn => Equals(dispatchType.EditValue, "IN");

        private void UpdateDispatchHint()
        {
            dispatchHint.Text = IsDispatchIn
                ? "Accepted by the destination store on the acceptance date. Compare with Dispatch IN at To Branch."
                : "Sent by the source on the submission date, including stock in transit. Compare with Dispatch OUT at From Branch.";
            SpecificColumnHeaders["PERIODOCITY"] = IsDispatchIn ? "Acceptance Period" : "Submission Period";
        }

        private void BindDestinations(DataTable active, string[] selection = null)
        {
            var destinations = new DataView(active);
            if (ReportType == "B" || ReportType == "I" || IsDispatchIn)
                destinations.RowFilter = "ISNULL(ISWAREHOUSE, false) = false AND BRANCHID NOT IN (45, " + string.Join(", ", excludedBranches) + ")";

            cmbBranch.Properties.DataSource = destinations.ToTable();
            if (selection == null)
                cmbBranch.CheckAll();
            else
                cmbBranch.EditValue = string.Join(",", destinations.Cast<DataRowView>()
                    .Select(row => row["BRANCHID"].ToString()).Where(selection.Contains));
        }

        private void DispatchTypeChanged(object sender, EventArgs e)
        {
            if (ReportType != "D" || !(cmbBranch.Properties.DataSource is DataTable previous)) return;

            UpdateDispatchHint();
            // Keep a narrowed selection across modes. All selected follows the new destination list.
            var selected = (cmbBranch.EditValue?.ToString() ?? string.Empty)
                .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(id => id.Trim()).ToArray();
            BindDestinations(Utility.GetBranchList(), selected.Length == previous.Rows.Count ? null : selected);
            if (ResultGrid != null) ResultGrid.DataSource = null;
        }

        public override bool ValidateMandatoryFields()
        {
            if (!base.ValidateMandatoryFields()) return false;
            if (ReportType == "C") return closureMode.ValidateDates();
            if (dtpFromDate.DateTime.Date <= dtpToDate.DateTime.Date)
                return true;
            XtraMessageBox.Show("From Date must be on or before To Date.", "Transaction Reports");
            dtpFromDate.Focus();
            return false;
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
                , { "ITEMID", rowhandle < 0 || itemId == null ? 0 : itemId }
                , { "CategoryID", cmbCategory.EditValue }
            };

            if (ReportType == "I" || ReportType == "D")
                parameters.Add("FromBranchID", cmbFromBranch.EditValue);

            if (ReportType == "D")
                parameters.Add("DispatchType", dispatchType.EditValue);

            if (ReportType == "C")
                parameters.Add("Running", closureMode.Running);

            return GetReportData(procedures[ReportType], parameters);
        }
    }
}
