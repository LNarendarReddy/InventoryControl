using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Modules.Reports.Definitions;

/// <summary>Same as ucBranchTransactions("C") in the Windows app.</summary>
public class CustomerRefunds : TransactionReport
{
    public override string Id => "stock.transaction-reports.customer-refunds";
    public override string Title => "Customer Refunds";
    public override ClosureMode Mode => new("Refunds");

    public override IReadOnlyList<Filter> Filters { get; } =
        [Periodicity, From, To, new("branches", "Branch", FilterKind.Branches), Category, Item];

    public override IReadOnlyList<IncludeOption> Includes { get; } =
    [
        Date,
        new("IncludeItem", "Item details",
            ["SKUCODE", "ITEMNAME", "ITEMCODE", "MRP", "COSTPRICEWOT", "COSTPRICEWT", "COSTPRICETAX", "SALEPRICEWOT", "SALEPRICEWT", "SALEPRICETAX",
                "QUANTITY", "REFUNDSTATUS", "APPROVEDBY", "APPROVEDDATE", "GSTCODE", "HSNCODE"], true),
        new("IncludeBranch", "Branch", ["BRANCHNAME"], true),
        CategoryName, SubCategoryName, Brand, Manufacturer with { Title = "SubManufacturer" },
        new("IncludeCustomerDetails", "Customer & Bill details", ["CUSTOMERNAME", "CUSTOMERNUMBER", "BILLNUMBER"])
    ];

    public override IReadOnlyDictionary<string, string> Headers { get; } = new Dictionary<string, string>
    {
        ["COSTPRICEWOT"] = "Average Cost WOT", ["COSTPRICEWT"] = "Average Cost WT", ["COSTPRICETAX"] = "Cost Price Tax",
        ["SALEPRICEWOT"] = "Sale Price WOT", ["SALEPRICEWT"] = "Sale Price WT", ["SALEPRICETAX"] = "Sale Price Tax",
        ["TOTALCPEWOT"] = "Total CP WOT", ["TOTALCPWT"] = "Total CP WT", ["TOTALCPTAX"] = "Total CP Tax",
        ["TOTALSPWOT"] = "Refund Value WOT", ["TOTALSPWT"] = "Refund Value WT", ["TOTALSPTAX"] = "Refund Tax",
        ["QUANTITY"] = "Refund Quantity", ["CUSTOMERNAME"] = "Customer Name", ["CUSTOMERNUMBER"] = "Customer Phone #"
    };

    public override ISet<string> NotTotalled => new HashSet<string>
        { "MRP", "COSTPRICEWOT", "COSTPRICEWT", "COSTPRICETAX", "SALEPRICEWOT", "SALEPRICEWT", "SALEPRICETAX" };

    protected override bool CommonLists => true;

    protected override Task<ResultTable> ReadAsync(ReportInput input, ReportContext context)
    {
        var parameters = Parameters(input);
        parameters["Running"] = input.Running;
        if (input.Running)
        {
            parameters["FromDate"] = parameters["ToDate"] = DateTime.Today;
            parameters["Periodicity"] = "Daily";
        }
        return ReadAsync("USP_RPT_CREFUND", parameters, context);
    }
}
