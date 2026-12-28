using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Modules.Reports.Definitions;

/// <summary>Same as ucBRefundWHReciept in the Windows app.</summary>
public class BranchRefundReceipts : TransactionReport
{
    public override string Id => "stock.transaction-reports.wh-branch-refunds-receipts";
    public override string Title => "WH Branch Refunds Receipts";

    public override IReadOnlyList<Filter> Filters { get; } =
    [
        Periodicity, From, To,
        new("branches", "Source", FilterKind.Branches),
        new("destinations", "Destination", FilterKind.Choices),
        Category, Item
    ];

    public override IReadOnlyList<IncludeOption> Includes { get; } =
    [
        Date,
        new("IncludeItem", "Item details",
            ["SKUCODE", "VENDORSKUCODE", "ITEMNAME", "ITEMCODE", "HSNCODE", "MRP", "GSTCODE", "COSTPRICEWOT", "COSTPRICETAX", "COSTPRICEWT",
                "APPROVEDBY", "APPROVEDDATE"], true),
        new("IncludeOriginalItem", "Original refund item", ["ORIGINALSKU", "ORIGINALITEM", "ORIGINALITEMCODE", "ORIGINALQUANTITY"]),
        TrayNumber,
        new("IncludeBranch", "Source Branch", ["SourceBranch"], true),
        CategoryName, SubCategoryName, Brand, Manufacturer,
        new("IncludeReason", "Reason", ["Reason"], true),
        new("IncludeRefundNumber", "Refund Number", ["BREFUNDNUMBER"])
    ];

    public override IReadOnlyDictionary<string, string> Headers { get; } = new Dictionary<string, string>
    {
        ["PERIODOCITY"] = "Acceptance Period", ["ReceivingBranch"] = "Destination", ["SourceBranch"] = "Source Branch",
        ["QUANTITY"] = "Received Quantity", ["ORIGINALSKU"] = "Original SKU", ["ORIGINALITEM"] = "Original Item",
        ["ORIGINALITEMCODE"] = "Original Item Code", ["ORIGINALQUANTITY"] = "Original Quantity", ["COSTPRICEWOT"] = "Average Cost WOT",
        ["COSTPRICEWT"] = "Average Cost WT", ["COSTPRICETAX"] = "Cost Price Tax", ["TOTALCPEWOT"] = "Total CP WOT",
        ["TOTALCPWT"] = "Total CP WT", ["TOTALCPTAX"] = "Total CP Tax", ["BREFUNDNUMBER"] = "Branch Refund #",
        ["APPROVEDBY"] = "Approved by", ["APPROVEDDATE"] = "Approved Date", ["HSNCODE"] = "HSN Code", ["TRAYNUMBER"] = "Tray #"
    };

    public override ISet<string> NotTotalled => new HashSet<string> { "MRP", "COSTPRICEWOT", "COSTPRICEWT", "COSTPRICETAX", "TRAYNUMBER" };

    public override Task<List<FilterOption>> OptionsAsync(string filter, ReportContext context) => WarehouseOptionsAsync(context);

    protected override Task<ResultTable> ReadAsync(ReportInput input, ReportContext context)
    {
        var parameters = Parameters(input);
        parameters["DestinationBranchID"] = Join(input.Chosen("destinations"));
        return ReadAsync("USP_RPT_WAREHOUSE_BREFUND_RECEIPT", parameters, context);
    }
}
