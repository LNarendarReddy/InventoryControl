using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Modules.Reports.Definitions;

/// <summary>Same as ucBranchTransactions("D") in the Windows app.</summary>
public class Dispatches : TransactionReport
{
    private const int In = 1, Out = 2;

    public override string Id => "stock.transaction-reports.dispatches";
    public override string Title => "Dispatches";

    public override IReadOnlyList<Filter> Filters { get; } =
    [
        new("dispatchType", "Dispatch Type", FilterKind.Choice),
        Periodicity, From, To,
        new("fromBranches", "From Branch", FilterKind.Choices),
        new("branches", "To Branch", FilterKind.Branches),
        Category, Item
    ];

    public override IReadOnlyList<IncludeOption> Includes { get; } =
    [
        Date,
        new("IncludeFromBranch", "From Branch", ["FROMBRANCH"], true),
        new("IncludeBranch", "To Branch", ["BRANCHNAME"], true),
        new("IncludeItem", "Item details",
            ["SKUCODE", "ITEMNAME", "ITEMCODE", "MRP", "GSTCODE", "Avg. CP WOT", "Avg. CP WT", "Avg. CP Tax", "SALEPRICEWOT", "SALEPRICEWT", "SALEPRICETAX"], true),
        CategoryName, SubCategoryName, Brand, Manufacturer, TrayNumber,
        new("IncludeDispatchNumber", "Dispatch #", ["DISPATCHNUMBER"]),
        new("IncludeSalePrice", "Sale prices", ["SALEPRICEWOT", "SALEPRICEWT", "SALEPRICETAX", "TOTALSPWOT", "TOTALSPWT", "TOTALSPTAX"])
    ];

    public override IReadOnlyDictionary<string, string> Headers { get; } = new Dictionary<string, string>
    {
        ["BRANCHNAME"] = "To Branch", ["FROMBRANCH"] = "From Branch", ["DISPATCHNUMBER"] = "Dispatch #", ["TRAYNUMBER"] = "Tray #",
        ["SALEPRICEWOT"] = "Sale Price WOT", ["SALEPRICEWT"] = "Sale Price WT", ["SALEPRICETAX"] = "Sale Price Tax",
        ["TOTALSPWOT"] = "Total SP WOT", ["TOTALSPWT"] = "Total SP WT", ["TOTALSPTAX"] = "Total SP Tax"
    };

    public override IReadOnlyDictionary<string, string> HeadersFor(ReportInput input) => new Dictionary<string, string>(Headers)
        { ["PERIODOCITY"] = input.Chosen("dispatchType")[0] == In ? "Acceptance Period" : "Submission Period" };

    public override ISet<string> NotTotalled => new HashSet<string>
        { "MRP", "Avg. CP WOT", "Avg. CP WT", "Avg. CP Tax", "SALEPRICEWOT", "SALEPRICEWT", "SALEPRICETAX", "TRAYNUMBER" };

    public override async Task<List<FilterOption>> OptionsAsync(string filter, ReportContext context)
    {
        if (filter == "fromBranches") return await WarehouseOptionsAsync(context);
        var stores = (await BranchesAsync(context)).Where(IsStore).Select(branch => branch.Id).ToArray();
        return
        [
            new(In, "Dispatch IN", Ticked: true, Branches: stores,
                Hint: "Accepted by the destination store on the acceptance date. Compare with Dispatch IN at To Branch."),
            new(Out, "Dispatch OUT",
                Hint: "Sent by the source on the submission date, including stock in transit. Compare with Dispatch OUT at From Branch.")
        ];
    }

    protected override Task<ResultTable> ReadAsync(ReportInput input, ReportContext context)
    {
        var parameters = Parameters(input);
        parameters["FromBranchID"] = Join(input.Chosen("fromBranches"));
        parameters["DispatchType"] = input.Chosen("dispatchType")[0] == In ? "IN" : "OUT";
        return ReadAsync("USP_RPT_DISPATCH", parameters, context);
    }
}
