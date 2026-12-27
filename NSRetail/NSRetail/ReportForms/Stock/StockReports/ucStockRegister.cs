using DevExpress.XtraEditors;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows.Forms;

namespace NSRetail.ReportForms.Stock.StockReports
{
    public partial class ucStockRegister : SearchCriteriaBase
    {
        private readonly char reportType;
        private readonly IncludeSettings includeItemDetails = new IncludeSettings("Item details", null,
            new List<string> { "SKUCODE", "ITEMNAME", "HSNCODE", "GSTCODE" }, true);

        public ucStockRegister() : this('B')
        {
        }

        public ucStockRegister(char reportType)
        {
            this.reportType = reportType;
            InitializeComponent();

            dtpFromDate.DateTime = DateTime.Today.AddDays(-7);
            dtpToDate.DateTime = DateTime.Today;
            SetPeriodicty(cmbPeriodicity, dtpFromDate, dtpToDate, adjustDateEditors: false);
            MandatoryFields = new List<BaseEdit> { cmbBranch, cmbPeriodicity, dtpFromDate, dtpToDate };
            IncludeSettingsCollection = new List<IncludeSettings>
            {
                includeItemDetails,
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
                { "PERIODOCITY", "Period" },
                { "CATEGORYNAME", "Category" },
                { "SUBCATEGORYNAME", "Sub category" },
                { "CLASSIFICATIONNAME", "Classification" },
                { "SUBCLASSIFICATIONNAME", "Sub classification" },
                { "BRANDNAME", "Brand" },
                { "MANUFACTURERNAME", "Manufacturer" },
                { "HSNCODE", "HSN Code" },
                { "GSTCODE", "GST Rate" },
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
            var fromDate = dtpFromDate.DateTime.Date;
            var toDate = dtpToDate.DateTime.Date;
            var periodicity = (string)cmbPeriodicity.EditValue;
            bool includeItems = includeItemDetails.Included;
            var parameters = new Dictionary<string, object>
            {
                { "CategoryID", Utility.CategoryID == 13 ? string.Empty : Utility.CategoryID.ToString() }
            };

            string procedureName;
            if (reportType == 'B')
            {
                procedureName = "USP_RPT_STOCK_REGISTER_BRANCH_V2";
            }
            else
            {
                procedureName = "USP_RPT_STOCK_REGISTER_LOCATION_V2";
                parameters["ReportType"] = reportType.ToString();
            }

            var branchSelections = GetBranchSelections(includeItems);
            return GetPeriodResults(fromDate, toDate, periodicity, includeItems, ReadPeriod);

            IEnumerable<DataTable> ReadPeriod(DateTime start, DateTime end)
            {
                parameters["FromDate"] = start;
                parameters["ToDate"] = end;
                foreach (string branchSelection in branchSelections)
                {
                    if (reportType == 'B')
                        parameters["BranchID"] = branchSelection;
                    yield return GetReportData(procedureName, parameters) as DataTable;
                }
            }
        }

        private string[] GetBranchSelections(bool includeItems)
        {
            if (reportType != 'B')
                return new[] { string.Empty };

            string selection = Convert.ToString(cmbBranch.EditValue);
            if (includeItems)
                return new[] { selection };

            // The register returns branch names. Put branches with the same name in separate calls.
            var selectedIds = new HashSet<int>(selection.Split(',').Select(int.Parse));
            var branches = (DataTable)cmbBranch.Properties.DataSource;
            return branches.AsEnumerable()
                .Where(row => selectedIds.Contains(row.Field<int>("BRANCHID")))
                .GroupBy(row => row.Field<string>("BRANCHNAME"))
                .SelectMany(group => group.Select((row, index) => new { Id = row.Field<int>("BRANCHID"), Index = index }))
                .GroupBy(branch => branch.Index)
                .Select(group => string.Join(",", group.Select(branch => branch.Id)))
                .ToArray();
        }

        internal static DataTable GetPeriodResults(DateTime fromDate, DateTime toDate, string periodicity,
            bool includeItems, Func<DateTime, DateTime, IEnumerable<DataTable>> readPeriod)
        {
            DataTable result = null;
            for (DateTime start = fromDate; start <= toDate;)
            {
                DateTime period = start;
                DateTime end = start;
                switch (periodicity)
                {
                    case "Monthly":
                        period = new DateTime(start.Year, start.Month, 1);
                        end = new DateTime(start.Year, start.Month, DateTime.DaysInMonth(start.Year, start.Month));
                        break;
                    case "Yearly":
                        period = new DateTime(start.Year, 1, 1);
                        end = new DateTime(start.Year, 12, 31);
                        break;
                }

                if (end > toDate)
                    end = toDate;

                foreach (DataTable table in readPeriod(start, end))
                {
                    if (table == null)
                        return null;

                    if (result == null)
                        result = CreateResultTable(table, includeItems);

                    if (includeItems)
                    {
                        foreach (DataRow source in table.Rows)
                        {
                            DataRow row = result.NewRow();
                            foreach (DataColumn column in result.Columns)
                                row[column] = column.ColumnName == "PERIODOCITY" ? period : source[column.ColumnName];
                            result.Rows.Add(row);
                        }
                    }
                    else
                    {
                        AppendSummaryRows(result, table, period);
                    }
                }

                if (end == toDate)
                    break;
                start = end.AddDays(1);
            }

            return result;
        }

        private static DataTable CreateResultTable(DataTable source, bool includeItems)
        {
            var result = new DataTable();
            foreach (DataColumn column in source.Columns)
            {
                if (column.ColumnName == "PURCHASEVALUE")
                    continue;
                if (includeItems || column.ColumnName == "BRANCHNAME" || column.DataType == typeof(decimal))
                    result.Columns.Add(column.ColumnName, column.DataType);
            }
            result.Columns.Add("PERIODOCITY", typeof(DateTime)).SetOrdinal(1);
            return result;
        }

        private static void AppendSummaryRows(DataTable result, DataTable source, DateTime period)
        {
            var measures = result.Columns.Cast<DataColumn>().Where(column => column.DataType == typeof(decimal)
                && column.ColumnName != "GROSSMARGINPERCENT").ToArray();
            foreach (var branch in source.AsEnumerable().GroupBy(row => row.Field<string>("BRANCHNAME")))
            {
                DataRow row = result.NewRow();
                row["BRANCHNAME"] = branch.Key;
                row["PERIODOCITY"] = period;
                foreach (DataColumn column in measures)
                {
                    var amounts = branch.Select(item => item.Field<decimal?>(column.ColumnName)).Where(value => value.HasValue);
                    decimal? sum = amounts.Aggregate((decimal?)null, (total, value) => (total ?? 0) + value);
                    row[column] = (object)sum ?? DBNull.Value;
                }

                decimal? sales = row.Field<decimal?>("NETSALEVALUEWOT");
                decimal? profit = row.Field<decimal?>("GROSSPROFIT");
                if (sales.HasValue && sales.Value != 0 && profit.HasValue)
                    row["GROSSMARGINPERCENT"] = Math.Round(profit.Value * 100 / sales.Value, 2, MidpointRounding.AwayFromZero);
                result.Rows.Add(row);
            }
        }
    }
}
