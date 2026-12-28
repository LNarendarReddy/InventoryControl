using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Modules.Reports.Definitions;

/// <summary>Same as ucSales in the Windows app.</summary>
public class Sales : Report
{
    private const string UnmaskCustomerPhone = "825FBF84-8FEB-4B5F-AB33-561A4751A76A::Execute";

    public override string Id => "stock.transaction-reports.sales";
    public override string Title => "Sales";
    public override ClosureMode Mode => new("Sales");

    public override IReadOnlyList<Filter> Filters { get; } =
    [
        new("periodicity", "Periodicity", FilterKind.Period) { Periods = ["Hourly", "Daily", "Monthly", "Yearly", "Fin. Yearly"], AdjustsDates = true },
        new("fromDate", "From Date", FilterKind.Date) { DefaultDays = -7 },
        new("toDate", "To Date", FilterKind.Date),
        new("branches", "Branch", FilterKind.Branches),
        new("categories", "Category", FilterKind.Categories),
        new("item", "Item Code", FilterKind.Item, Required: false)
    ];

    public override IReadOnlyList<IncludeOption> Includes { get; } =
    [
        new("IncludeDate", "Date", ["PERIODOCITY"], true),
        new("IncludeItem", "Item details", ["SKUCODE", "ITEMNAME", "UQCCODE"], true),
        new("IncludeItemPrice", "Item Price details", ["ITEMCODE", "MRP", "SALEPRICE", "SALEPRICEWOT", "SALEPRICETAX", "HSNCODE"], true),
        new("IncludeBranch", "Branch", ["BRANCHNAME"], true),
        new("IncludeCounter", "Counter", ["COUNTERNAME"]),
        new("IncludeCategory", "Category", ["CATEGORYNAME"]),
        new("IncludeSubCategory", "SubCategory", ["SUBCATEGORYNAME"]),
        new("IncludeClassification", "Classification", ["CLASSIFICATIONNAME"]),
        new("IncludeSubClassification", "Sub Classification", ["SUBCLASSIFICATIONNAME"]),
        new("IncludeStock", "Stock", ["WHSTOCK", "BRANCHSTOCK"]),
        new("IncludeOffer", "Is offer", ["ISOFFER", "OFFERCODE", "BASEOFFERCODE"]),
        new("IncludeTax", "Tax wise", ["GSTCODE"]),
        new("IncludeBillDetails", "Bill details",
            ["BILLCREATEDBY", "BILLNUMBER", "CREATEDTIME", "ISDOORDELIVERY", "CUSTOMERNAME", "CUSTOMERNUMBER", "CUSTOMERGST", "IsIGSTBill"]),
        new("IncludeBrand", "Brand", ["BRANDNAME"]),
        new("IncludeManufacturer", "SubManufacturer", ["MANUFACTURERNAME"])
    ];

    public override IReadOnlyDictionary<string, string> Headers { get; } = new Dictionary<string, string>
    {
        ["TOTALSALEPRICEWOT"] = "Total Sale Price WOT", ["TOTALSALETAX"] = "Total Sale Price Tax", ["TOTALSALEPRICEWT"] = "Total Sale Price WT",
        ["SALEPRICEWOT"] = "Sale Price WOT", ["SALEPRICETAX"] = "Sale Price Tax", ["SALEQUANTITY"] = "Sale Quantity",
        ["ISOFFER"] = "Item Offer applied", ["WHSTOCK"] = "Warehouse Stock", ["BRANCHSTOCK"] = "Branch Stock",
        ["OFFERCODE"] = "Offer Code", ["BASEOFFERCODE"] = "Base Offer Code", ["BILLCREATEDBY"] = "Bill Created By",
        ["CREATEDTIME"] = "Created Time", ["ISDOORDELIVERY"] = "Is Door Delivery?", ["CUSTOMERNAME"] = "Customer Name",
        ["CUSTOMERNUMBER"] = "Customer #", ["CUSTOMERGST"] = "Customer GST", ["HSNCODE"] = "HSN Code", ["UQCCODE"] = "UQC Code",
        ["IsIGSTBill"] = "Is IGST Bill"
    };

    public override ISet<string> NotTotalled => new HashSet<string> { "MRP", "SALEPRICE", "SALEPRICEWOT", "SALEPRICETAX" };

    public override ISet<string> HiddenColumns(ReportInput input) =>
        input.Has("IncludeItem") || input.Has("IncludeItemPrice") ? new HashSet<string>() : new HashSet<string> { "SALEQUANTITY" };

    protected override Task<ResultTable> ReadAsync(ReportInput input, ReportContext context)
    {
        var parameters = IncludeParameters(input);
        parameters["BranchID"] = Join(input.Branches, 500);
        parameters["FromDate"] = input.Running ? DateTime.Today : input.From;
        parameters["ToDate"] = input.Running ? DateTime.Today : input.To;
        parameters["Periodicity"] = input.Running ? "Daily" : input.Periodicity;
        parameters["Running"] = input.Running;
        parameters["ITEMID"] = input.ItemId ?? 0;
        parameters["CategoryID"] = Join(input.Categories, 500);
        parameters["UnmaskCustomerPhone"] = AccessService.Has(context.Access, UnmaskCustomerPhone);
        return context.Database.ReadProcedureAsync("USP_RPT_SALES", parameters, context.User.Database, context.Cancel);
    }
}