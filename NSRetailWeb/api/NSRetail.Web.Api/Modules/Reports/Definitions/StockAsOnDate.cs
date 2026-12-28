using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Modules.Reports.Definitions;

/// <summary>Same as ucStockAsOnDate in the Windows app.</summary>
public abstract class StockAsOnDate(string location, string title, string procedure) : Report
{
    protected static readonly int[] NotStores = [45, 91, 92, 97, 100, 103];

    public override string Id => $"stock.stock-reports.stock-as-on-date.{location}";
    public override string Title => $"Stock As On Date - {title}";

    public override IReadOnlyList<Filter> Filters { get; } =
    [
        new("asOnDate", "As on Date", FilterKind.Date),
        new("branches", "Branch", FilterKind.Branches),
        new("categories", "Category", FilterKind.Categories),
        new("item", "Item Code", FilterKind.Item, Required: false)
    ];

    public override IReadOnlyList<IncludeOption> Includes { get; } =
    [
        new("IncludeItemCodeMRP", "Item Code & MRP", ["ITEMCODE", "MRP"]),
        new("IncludeCategory", "Category & Sub category", ["CATEGORYNAME", "SUBCATEGORYNAME"]),
        new("IncludeClassification", "Classification & Sub classification", ["CLASSIFICATIONNAME", "SUBCLASSIFICATIONNAME"]),
        new("IncludeHSN", "HSN", ["HSNCODE"]),
        new("IncludeLatestCP", "Latest Cost price & totals",
            ["LATESTCOSTPRICEWOT", "LATESTCOSTPRICETAX", "LATESTCOSTPRICEWT", "TOTALLATESTCOSTPRICEWOT", "TOTALLATESTCOSTPRICEWT"], true),
        new("IncludeAvgCP", "Avg. Cost price & totals",
            ["AVGCOSTPRICEWOT", "AVGCOSTPRICETAX", "AVGCOSTPRICEWT", "TOTALAVGCOSTPRICEWOT", "TOTALAVGCOSTPRICEWT"], true),
        new("IncludeBrand", "Brand & Manufacturer", ["BRANDNAME", "MANUFACTURERNAME"])
    ];

    public override IReadOnlyDictionary<string, string> Headers { get; } = new Dictionary<string, string>
    {
        ["QTYORWGHT"] = "Quantity or Weight in KG(s)", ["SUBCATEGORYNAME"] = "Sub category", ["SUBCLASSIFICATIONNAME"] = "Sub classification",
        ["HSNCODE"] = "HSN Code", ["LATESTCOSTPRICEWOT"] = "Latest CP W\\O Tax", ["LATESTCOSTPRICETAX"] = "Latest CP Tax",
        ["LATESTCOSTPRICEWT"] = "Latest CP With Tax", ["TOTALLATESTCOSTPRICEWOT"] = "Total Latest CP W\\O Tax",
        ["TOTALLATESTCOSTPRICEWT"] = "Total Latest CP With Tax", ["AVGCOSTPRICEWOT"] = "Avg. CP W\\O Tax",
        ["AVGCOSTPRICETAX"] = "Avg. CP Tax", ["AVGCOSTPRICEWT"] = "Avg. CP With Tax",
        ["TOTALAVGCOSTPRICEWOT"] = "Total Avg. CP W\\O Tax", ["TOTALAVGCOSTPRICEWT"] = "Total Avg. CP With Tax",
        ["LATESTSUPPLIERNAME"] = "Supplier Name (Latest Supplier)", ["REFUNDPATH"] = "Refund Path",
        ["CURRENTSTOCK"] = "Current Stock", ["COUNTINGDATE"] = "Counting Date"
    };

    public override ISet<string> HiddenColumns(ReportInput input) => new HashSet<string>
    {
        "OPENINGSTOCK", "STOCKENTRY", "STOCKDISPATCHIN", "STOCKDISPATCHOUT", "CUSTOMERREFUND",
        "BRANCHREFUND", "SUPPLIERRETURNS", "SALE", "STOCKADJUSTMENT"
    };

    protected abstract bool IsLocation(Branch branch);
    public override async Task<List<Branch>> BranchesAsync(ReportContext context) =>
        (await context.Lookups.BranchesAsync(context.User.Database, includeDeleted: false)).Where(IsLocation).ToList();
    public override bool IsBranchTicked(Branch branch) => true;

    protected override Task<ResultTable> ReadAsync(ReportInput input, ReportContext context)
    {
        var parameters = IncludeParameters(input);
        parameters["BranchID"] = Join(input.Branches, 2000);
        parameters["AsOnDate"] = input.AsOnDate!.Value.ToDateTime(TimeOnly.MinValue);
        parameters["ITEMID"] = input.ItemId ?? 0;
        parameters["CategoryID"] = Join(input.Categories, 500);
        return context.Database.ReadProcedureAsync(procedure, parameters, context.User.Database, context.Cancel);
    }
}

public class StockAsOnDateBranch() : StockAsOnDate("branch", "Branch", "USP_RPT_STOCK_ASOFDATE_BRANCH_V2")
{
    protected override bool IsLocation(Branch branch) => !NotStores.Contains(branch.Id);
}

public class StockAsOnDateWarehouse() : StockAsOnDate("warehouse", "Warehouse", "USP_RPT_STOCK_ASOFDATE_WH_V2")
{
    protected override bool IsLocation(Branch branch) => branch.Id == 45;
    public override bool IsCategoryTicked(Category category) => true;
}

public class StockAsOnDateDamage() : StockAsOnDate("damage-and-wastage", "Damage & Wastage", "USP_RPT_STOCK_ASOFDATE_DW_V2")
{
    private IReadOnlyList<IncludeOption>? includes;
    public override IReadOnlyList<IncludeOption> Includes => includes ??=
    [
        .. base.Includes,
        new("IncludeLatestSupplier", "Latest Supplier", ["LATESTSUPPLIERNAME"]),
        new("IncludeRefundPath", "Refund Path", ["REFUNDPATH"])
    ];
    protected override bool IsLocation(Branch branch) => branch.Id == 100;
    public override bool IsCategoryTicked(Category category) => true;
}