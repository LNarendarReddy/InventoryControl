using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Modules.Reports.Definitions;

/// <summary>Same as ucPurchases in the Windows app.</summary>
public class Purchases : TransactionReport
{
    public override string Id => "stock.transaction-reports.purchases";
    public override string Title => "Purchases";

    public override IReadOnlyList<Filter> Filters { get; } =
    [
        Periodicity, From, To,
        new("supplier", "Supplier", FilterKind.Choice),
        new("branches", "Receiving Branch", FilterKind.Branches),
        Category, Item
    ];

    public override IReadOnlyList<IncludeOption> Includes { get; } =
    [
        Date,
        new("IncludeItem", "Item details",
            ["SKUCODE", "ITEMNAME", "ITEMCODE", "MRP", "COSTPRICEWOT", "COSTPRICEWT", "COSTPRICETAX", "AVGCOSTPRICEWOT", "AVGCOSTPRICEWT"], true),
        new("IncludeSupplier", "Supplier", ["DEALERNAME", "SUPPLIERINVOICENO", "GSTIN"], true),
        CategoryName, SubCategoryName,
        new("IncludeTax", "Tax wise", ["GSTCODE"]),
        new("IncludeDiscount", "Discount & scheme details", ["DISCOUNTFLAT", "DISCOUNTPERCENTAGE", "SCHEMEFLAT", "SCHEMEPERCENTAGE"]),
        Brand, Manufacturer,
        new("IncludeReceivingBranch", "Receiving Branch", ["RECEIVINGBRANCH"])
    ];

    public override IReadOnlyDictionary<string, string> Headers { get; } = new Dictionary<string, string>
    {
        ["TOTALCPEWOT"] = "Actual Purchase Value WOT", ["TOTALTAX"] = "Total Tax", ["TOTALCPWT"] = "Actual Purchase Value WT",
        ["COSTPRICEWOT"] = "Cost Price WOT", ["COSTPRICETAX"] = "Tax", ["COSTPRICEWT"] = "Cost Price WT",
        ["FINALPRICEWOTAX"] = "Final Price WOT", ["FINALPRICE"] = "Final Price WT", ["AVGCOSTPRICEWOT"] = "Average Cost Price WOT",
        ["AVGCOSTPRICEWT"] = "Average Cost Price WT", ["PURCHASECOSTVALUE"] = "Purchase Value at Avg Cost WOT",
        ["PURCHASECOSTVALUEWT"] = "Purchase Value at Avg Cost WT", ["PURCHASEQUANTITY"] = "Purchase Quantity",
        ["SUPPLIERINVOICENO"] = "Invoice #", ["DISCOUNTFLAT"] = "Discount flat", ["DISCOUNTPERCENTAGE"] = "Discount %",
        ["SCHEMEFLAT"] = "Scheme flat", ["SCHEMEPERCENTAGE"] = "Scheme %", ["GSTIN"] = "Supplier GSTIN", ["RECEIVINGBRANCH"] = "Receiving Branch"
    };

    public override ISet<string> NotTotalled => new HashSet<string>
        { "COSTPRICEWOT", "COSTPRICEWT", "COSTPRICETAX", "MRP", "AVGCOSTPRICEWOT", "AVGCOSTPRICEWT", "DISCOUNTPERCENTAGE", "SCHEMEPERCENTAGE" };

    public override async Task<List<FilterOption>> OptionsAsync(string filter, ReportContext context) =>
        [new(0, "ALL", Ticked: true), .. (await context.Lookups.SuppliersAsync(context.User.Database)).Select(supplier => new FilterOption(supplier.Id, supplier.Name))];

    protected override Task<ResultTable> ReadAsync(ReportInput input, ReportContext context)
    {
        var parameters = Parameters(input);
        parameters["DealerID"] = input.Chosen("supplier")[0];
        return ReadAsync("USP_RPT_PURCHASES", parameters, context);
    }
}
