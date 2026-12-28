using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Modules.Reports.Definitions;

/// <summary>Same as ucBranchTransactions("B") in the Windows app.</summary>
public class BranchRefunds : TransactionReport
{
    public override string Id => "stock.transaction-reports.branch-refunds";
    public override string Title => "Branch Refunds";

    public override IReadOnlyList<Filter> Filters { get; } =
        [Periodicity, From, To, new("branches", "Branch", FilterKind.Branches), Category, Item];

    public override IReadOnlyList<IncludeOption> Includes { get; } =
    [
        Date,
        new("IncludeItem", "Item details",
            ["SKUCODE", "VENDORSKUCODE", "ITEMNAME", "ITEMCODE", "MRP", "COSTPRICEWOT", "COSTPRICEWT", "COSTPRICETAX",
                "REFUNDSTATUS", "APPROVEDBY", "APPROVEDDATE", "GSTCODE", "HSNCODE"], true),
        new("IncludeBranch", "Branch", ["BRANCHNAME"], true),
        CategoryName, SubCategoryName, Brand, Manufacturer with { Title = "SubManufacturer" },
        new("IncludeReason", "Reason", ["Reason"]),
        new("IncludeDestination", "Destination", ["DestinationBranch"]),
        new("IncludeRefundNumber", "Refund Number", ["BREFUNDNUMBER"]),
        new("IncludeDescription", "Description", ["Description"]),
        TrayNumber
    ];

    public override IReadOnlyDictionary<string, string> Headers { get; } = new Dictionary<string, string>
    {
        ["PERIODOCITY"] = "Submission Period", ["BRANCHNAME"] = "Source Branch", ["DestinationBranch"] = "Destination",
        ["QUANTITY"] = "Refund Quantity", ["COSTPRICEWOT"] = "Average Cost WOT", ["COSTPRICEWT"] = "Average Cost WT",
        ["COSTPRICETAX"] = "Cost Price Tax", ["TOTALCPEWOT"] = "Total CP WOT", ["TOTALCPWT"] = "Total CP WT", ["TOTALCPTAX"] = "Total CP Tax",
        ["BREFUNDNUMBER"] = "Branch Refund #", ["REFUNDSTATUS"] = "Refund Status", ["APPROVEDBY"] = "Approved by",
        ["APPROVEDDATE"] = "Approved Date", ["HSNCODE"] = "HSN Code", ["TRAYNUMBER"] = "Tray #"
    };

    public override ISet<string> NotTotalled => new HashSet<string> { "MRP", "COSTPRICEWOT", "COSTPRICEWT", "COSTPRICETAX", "TRAYNUMBER" };

    public override async Task<List<Branch>> BranchesAsync(ReportContext context) =>
        (await base.BranchesAsync(context)).Where(IsStore).ToList();

    protected override Task<ResultTable> ReadAsync(ReportInput input, ReportContext context) =>
        ReadAsync("USP_RPT_STORE_BREFUND_REGISTER", Parameters(input), context);
}
