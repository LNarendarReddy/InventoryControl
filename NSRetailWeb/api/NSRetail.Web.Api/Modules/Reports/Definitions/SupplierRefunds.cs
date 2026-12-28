using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Modules.Reports.Definitions;

/// <summary>Same as ucSupplierRefunds in the Windows app.</summary>
public class SupplierRefunds : TransactionReport
{
    public override string Id => "stock.transaction-reports.supplier-refunds";
    public override string Title => "Supplier Refunds";

    public override IReadOnlyList<Filter> Filters { get; } =
    [
        Periodicity, From, To,
        new("branches", "Branch", FilterKind.Branches),
        new("reportMode", "Report Mode", FilterKind.Choice),
        Item
    ];

    public override IReadOnlyList<IncludeOption> Includes { get; } =
    [
        Date,
        new("IncludeItem", "Item details",
            ["SKUCODE", "VENDORSKUCODE", "ITEMNAME", "ITEMCODE", "HSNCODE", "MRP", "GSTCODE", "COSTPRICEWOT", "COSTPRICEWT", "COSTPRICETAX"], true),
        CategoryName, SubCategoryName, Brand, Manufacturer,
        new("IncludeRefundNumber", "Return Number", ["SUPPLIERRETURNSNO"]),
        new("IncludeSupplier", "Supplier", ["SupplierName"]),
        new("IncludeUserDetails", "User Details", ["CreatedBy", "CreatedDate"])
    ];

    public override IReadOnlyDictionary<string, string> Headers { get; } = new Dictionary<string, string>
    {
        ["PERIODOCITY"] = "Debit Note Period", ["SourceBranch"] = "Source Branch", ["SupplierName"] = "Supplier Name",
        ["SUPPLIERRETURNSNO"] = "Debit Note #", ["QUANTITY"] = "Refund Quantity", ["COSTPRICEWOT"] = "Actual Cost WOT",
        ["COSTPRICEWT"] = "Actual Cost WT", ["COSTPRICETAX"] = "Cost Tax", ["TOTALCPWOT"] = "Actual Refund Value WOT",
        ["TOTALCPWT"] = "Actual Refund Value WT", ["TOTALCPTAX"] = "Actual Refund Tax", ["STOCKVALUEWOT"] = "Stock Value at Avg Cost WOT",
        ["STOCKVALUEWT"] = "Stock Value at Avg Cost WT", ["CreatedBy"] = "Refund By", ["CreatedDate"] = "Refund Date", ["HSNCODE"] = "HSN Code"
    };

    public override ISet<string> NotTotalled => new HashSet<string> { "MRP", "COSTPRICEWOT", "COSTPRICEWT", "COSTPRICETAX", "SUPPLIERRETURNSNO" };

    // The ids are the values of @ReportMode.
    public override Task<List<FilterOption>> OptionsAsync(string filter, ReportContext context) => Task.FromResult<List<FilterOption>>(
        [new(2, "All posted returns (Stock Register)", Ticked: true), new(0, "Supplier returns only"), new(1, "Write-off/Nullify Only")]);

    protected override Task<ResultTable> ReadAsync(ReportInput input, ReportContext context)
    {
        var parameters = Parameters(input);
        parameters["ReportMode"] = input.Chosen("reportMode")[0];
        return ReadAsync("USP_RPT_SUPPLIER_RETURNS_REGISTER", parameters, context);
    }
}
