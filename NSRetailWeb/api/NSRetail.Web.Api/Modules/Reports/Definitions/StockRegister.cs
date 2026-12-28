using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Modules.Reports.Definitions;

/// <summary>Same as ucStockRegister in the Windows app, including how it builds days, months and years.</summary>
public abstract class StockRegister(char type, string location, string title) : Report
{
    private const string ItemDetails = "ItemDetails", Period = "PERIODOCITY", Margin = "GROSSMARGINPERCENT";
    private static readonly int[] NotStores = [45, 91, 92, 97, 100, 103];
    private bool IsBranch => type == 'B';

    public override string Id => $"stock.stock-reports.stock-register.{location}";
    public override string Title => $"Stock Register - {title}";
    public override string? Note => "All monetary values exclude GST";

    public override IReadOnlyList<Filter> Filters { get; } =
    [
        new("branches", "Branch", FilterKind.Branches),
        new("periodicity", "Period", FilterKind.Period) { Periods = ["Daily", "Monthly", "Yearly"] },
        new("fromDate", "From Date", FilterKind.Date) { DefaultDays = -7 },
        new("toDate", "To Date", FilterKind.Date)
    ];

    public override IReadOnlyList<IncludeOption> Includes { get; } =
    [
        new(ItemDetails, "Item details", ["SKUCODE", "ITEMNAME", "HSNCODE", "GSTCODE"], true, IsParameter: false),
        new("IncludeCategory", "Category & Sub category", ["CATEGORYNAME", "SUBCATEGORYNAME"]),
        new("IncludeClassification", "Classification & Sub classification", ["CLASSIFICATIONNAME", "SUBCLASSIFICATIONNAME"]),
        new("IncludeBrand", "Brand & Manufacturer", ["BRANDNAME", "MANUFACTURERNAME"]),
        new("IncludeClosingSnapshot", "Closing Stock As On Date and Reconciliation", ["CLOSINGQUANTITY", "RECONCILIATIONQUANTITY"])
    ];

    public override IReadOnlyDictionary<string, string> Headers => new Dictionary<string, string>
    {
        ["SUBCATEGORYNAME"] = "Sub category", ["SUBCLASSIFICATIONNAME"] = "Sub classification", ["HSNCODE"] = "HSN Code", ["GSTCODE"] = "GST Rate",
        ["OPENINGQUANTITY"] = "Opening Quantity", ["OPENINGVALUE"] = "Opening Value",
        ["PURCHASEQUANTITY"] = "Purchase Quantity", ["PURCHASECOSTVALUE"] = "Purchase Value",
        ["DISPATCHINQUANTITY"] = IsBranch ? "Dispatch Quantity" : "Dispatch In Quantity",
        ["DISPATCHINVALUE"] = IsBranch ? "Dispatch Value" : "Dispatch In Value",
        ["DISPATCHOUTQUANTITY"] = "Dispatch Out Quantity", ["DISPATCHOUTVALUE"] = "Dispatch Out Value",
        ["SALEQUANTITY"] = "Sale Quantity", ["SALECOSTVALUE"] = "Sale Value", ["SALEVALUE"] = "Billed Sales Value",
        ["CUSTOMERRETURNQUANTITY"] = "Customer Return Quantity", ["CUSTOMERRETURNVALUE"] = "Customer Return Value",
        ["BRANCHRETURNQUANTITY"] = IsBranch ? "Branch Return Quantity" : "Branch Return In Quantity",
        ["BRANCHRETURNVALUE"] = IsBranch ? "Branch Return Value" : "Branch Return In Value",
        ["SUPPLIERRETURNQUANTITY"] = "Supplier Return Quantity", ["SUPPLIERRETURNVALUE"] = "Supplier Return Value",
        ["STOCKADJUSTMENTQUANTITY"] = "Stock Adjustment Quantity", ["STOCKADJUSTMENTVALUE"] = "Stock Adjustment Value",
        ["CALCULATEDCLOSINGQUANTITY"] = "Closing Quantity", ["CLOSINGQUANTITY"] = "Closing Quantity (As On Date)",
        ["RECONCILIATIONQUANTITY"] = "Reconciliation Quantity (+/-)", ["CLOSINGVALUE"] = "Closing Value",
        ["NETSALEQUANTITY"] = "Actual Sales Quantity", ["NETSALEVALUEWOT"] = "Actual Sales Value",
        ["NETCOSTVALUEWOT"] = "Cost of Actual Sales", ["GROSSPROFIT"] = "Gross Profit", [Margin] = "Gross Margin %"
    };

    public override ISet<string> NotTotalled => new HashSet<string> { Margin };

    public override ISet<string> HiddenColumns(ReportInput input)
    {
        var hidden = new HashSet<string> { "HSNCODE", "GSTCODE" };
        if (IsBranch) hidden.UnionWith(["DISPATCHOUTQUANTITY", "DISPATCHOUTVALUE"]);
        return hidden;
    }

    public override async Task<List<Branch>> BranchesAsync(ReportContext context) =>
        (await context.Lookups.BranchesAsync(context.User.Database, includeDeleted: false)).Where(branch => type switch
        {
            'W' => branch.Id == 45,
            'D' => branch.Id == 100,
            _ => !branch.IsWarehouse && !NotStores.Contains(branch.Id)
        }).ToList();
    public override bool IsBranchTicked(Branch branch) => true;

    protected override async Task<ResultTable> ReadAsync(ReportInput input, ReportContext context)
    {
        bool items = input.Has(ItemDetails);
        int category = context.User.CategoryId;
        var parameters = IncludeParameters(input);
        parameters["CategoryID"] = category == 13 ? "" : category.ToString();
        if (!IsBranch) parameters["ReportType"] = type.ToString();

        List<DataColumnInfo>? columns = null;
        int[] sources = [];
        var rows = new List<object?[]>();
        foreach (var (start, end, period) in Periods(input.From, input.To, input.Periodicity!))
        {
            foreach (string? branches in await BranchCallsAsync(input, items, context))
            {
                parameters["FromDate"] = start;
                parameters["ToDate"] = end;
                if (branches is not null) parameters["BranchID"] = branches;
                var table = await context.Database.ReadProcedureAsync(
                    IsBranch ? "USP_RPT_STOCK_REGISTER_BRANCH_V2" : "USP_RPT_STOCK_REGISTER_LOCATION_V2",
                    parameters, context.User.Database, context.Cancel);
                if (columns is null)
                {
                    sources = Enumerable.Range(0, table.Columns.Count).Where(i => table.Columns[i] is var column && column.Name != "PURCHASEVALUE"
                        && (items || column.Name == "BRANCHNAME" || column.Type == typeof(decimal))).ToArray();
                    columns = sources.Select(i => table.Columns[i]).ToList();
                    columns.Insert(1, new DataColumnInfo(Period, typeof(DateTime)));
                }
                if (items)
                    rows.AddRange(table.Rows.Select(row => WithPeriod(Array.ConvertAll(sources, i => row[i]), period)));
                else
                    rows.AddRange(Summarise(table, sources).Select(row => WithPeriod(row, period)));
            }
        }
        return new ResultTable(columns!, rows);
    }

    private static object?[] WithPeriod(object?[] row, DateTime period) => [row[0], period, .. row[1..]];

    private static IEnumerable<object?[]> Summarise(ResultTable table, int[] sources)
    {
        int branch = table.IndexOf("BRANCHNAME"), net = table.IndexOf("NETSALEVALUEWOT"), profit = table.IndexOf("GROSSPROFIT"), margin = table.IndexOf(Margin);
        foreach (var group in table.Rows.GroupBy(row => (string?)row[branch]))
        {
            decimal? Sum(int column) => group.Select(row => (decimal?)row[column]).Where(value => value.HasValue)
                .Aggregate((decimal?)null, (total, value) => (total ?? 0) + value);
            decimal? sales = Sum(net), grossProfit = Sum(profit);
            yield return Array.ConvertAll(sources, i => i == branch ? group.Key
                : i != margin ? Sum(i)
                : sales is not (null or 0) && grossProfit.HasValue
                    ? Math.Round(grossProfit.Value * 100 / sales.Value, 2, MidpointRounding.AwayFromZero) : (object?)null);
        }
    }

    /// <summary>The procedure returns branch names. Without item details, branches that share a name go in separate calls.</summary>
    private async Task<List<string?>> BranchCallsAsync(ReportInput input, bool items, ReportContext context)
    {
        if (!IsBranch) return [null];
        if (items) return [Join(input.Branches, 2000)];
        return (await BranchesAsync(context)).Where(branch => input.Branches.Contains(branch.Id))
            .GroupBy(branch => branch.Name, StringComparer.Ordinal)
            .SelectMany(group => group.Select((branch, index) => (branch.Id, index)))
            .GroupBy(entry => entry.index)
            .Select(group => (string?)Join(group.Select(entry => entry.Id), 2000)).ToList();
    }

    public static IEnumerable<(DateTime Start, DateTime End, DateTime Period)> Periods(DateTime from, DateTime to, string periodicity)
    {
        for (DateTime start = from; start <= to;)
        {
            DateTime period = periodicity switch
            {
                "Monthly" => new DateTime(start.Year, start.Month, 1),
                "Yearly" => new DateTime(start.Year, 1, 1),
                _ => start
            };
            DateTime end = periodicity switch
            {
                "Monthly" => period.AddMonths(1).AddDays(-1),
                "Yearly" => period.AddYears(1).AddDays(-1),
                _ => start
            };
            if (end > to) end = to;
            yield return (start, end, period);
            start = end.AddDays(1);
        }
    }
}

public class StockRegisterBranch() : StockRegister('B', "branch", "Branch");
public class StockRegisterWarehouse() : StockRegister('W', "warehouse", "Warehouse");
public class StockRegisterDamage() : StockRegister('D', "damage-and-wastage", "Damage & Wastage");