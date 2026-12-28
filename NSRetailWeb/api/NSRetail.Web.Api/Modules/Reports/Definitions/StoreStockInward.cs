using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Modules.Reports.Definitions;

/// <summary>Same as ucBranchTransactions("I") in the Windows app.</summary>
public class StoreStockInward : TransactionReport
{
    private const int DirectPurchases = -1; // Source of direct purchases in USP_RPT_STORE_STOCK_INWARD.

    public override string Id => "stock.transaction-reports.store-stock-inward";
    public override string Title => "Store Stock Inward";

    public override IReadOnlyList<Filter> Filters { get; } =
    [
        Periodicity, From, To,
        new("fromBranches", "From", FilterKind.Choices),
        new("branches", "To Branch", FilterKind.Branches),
        Category, Item
    ];

    public override IReadOnlyList<IncludeOption> Includes { get; } =
    [
        Date,
        new("IncludeItem", "Item details",
            ["SKUCODE", "ITEMNAME", "ITEMCODE", "MRP", "COSTPRICEWOT", "COSTPRICEWT", "COSTPRICETAX", "AVGCOSTPRICEWOT", "AVGCOSTPRICEWT"], true),
        new("IncludeSource", "Source", ["SOURCE"]),
        new("IncludeDocumentNumber", "Document Number", ["DOCUMENTNUMBER"]),
        CategoryName, SubCategoryName,
        new("IncludeTax", "Tax wise", ["GSTCODE"]),
        new("IncludeDiscount", "Discount & scheme details", ["DISCOUNTFLAT", "DISCOUNTPERCENTAGE", "SCHEMEFLAT", "SCHEMEPERCENTAGE"]),
        Brand, Manufacturer, TrayNumber
    ];

    public override IReadOnlyDictionary<string, string> Headers { get; } = new Dictionary<string, string>
    {
        ["RECEIVINGBRANCH"] = "To Branch", ["PURCHASEVALUEWOT"] = "Actual Purchase Value WOT", ["PURCHASEVALUEWT"] = "Actual Purchase Value WT",
        ["AVGCOSTPRICEWOT"] = "Average Cost Price WOT", ["AVGCOSTPRICEWT"] = "Average Cost Price WT",
        ["STOCKVALUEWOT"] = "Stock Value at Avg Cost WOT", ["STOCKVALUEWT"] = "Stock Value at Avg Cost WT",
        ["MOVEMENTTYPE"] = "Movement Type", ["SOURCE"] = "Source", ["DOCUMENTNUMBER"] = "Document Number",
        ["COSTPRICEWOT"] = "Cost Price WOT", ["COSTPRICEWT"] = "Cost Price WT", ["COSTPRICETAX"] = "Tax",
        ["TOTALCOSTWOT"] = "Total Cost Without Tax", ["TOTALCOSTWT"] = "Total Cost With Tax", ["TOTALTAX"] = "Total Tax",
        ["DISCOUNTFLAT"] = "Discount Flat", ["DISCOUNTPERCENTAGE"] = "Discount %", ["SCHEMEFLAT"] = "Scheme Flat",
        ["SCHEMEPERCENTAGE"] = "Scheme %", ["TRAYNUMBER"] = "Tray #"
    };

    public override ISet<string> NotTotalled => new HashSet<string>
    {
        "MRP", "COSTPRICEWOT", "COSTPRICEWT", "COSTPRICETAX", "AVGCOSTPRICEWOT", "AVGCOSTPRICEWT",
        "DISCOUNTPERCENTAGE", "SCHEMEPERCENTAGE", "TRAYNUMBER"
    };

    // These totals mix invoice values and dispatch costs, so the Windows app hides them too.
    public override ISet<string> HiddenColumns(ReportInput input) => new HashSet<string> { "TOTALCOSTWOT", "TOTALCOSTWT", "TOTALTAX" };

    public override async Task<List<Branch>> BranchesAsync(ReportContext context) =>
        (await base.BranchesAsync(context)).Where(IsStore).ToList();

    public override async Task<List<FilterOption>> OptionsAsync(string filter, ReportContext context) =>
        [.. (await base.BranchesAsync(context)).Select(branch => new FilterOption(branch.Id, branch.Name, Ticked: true)),
            new(DirectPurchases, "Direct supplier purchases", Ticked: true)];

    protected override Task<ResultTable> ReadAsync(ReportInput input, ReportContext context)
    {
        var parameters = Parameters(input);
        parameters["FromBranchID"] = Join(input.Chosen("fromBranches"));
        return ReadAsync("USP_RPT_STORE_STOCK_INWARD", parameters, context);
    }
}
