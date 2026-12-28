using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Modules.Reports.Definitions;

/// <summary>Same as ucStockAdjustment in the Windows app.</summary>
public class StockAdjustments : TransactionReport
{
    public override string Id => "stock.transaction-reports.stock-adjustment-report";
    public override string Title => "Stock Adjustment Report";

    public override IReadOnlyList<Filter> Filters { get; } =
        [new("branches", "Branch", FilterKind.Branches), Category, Item, From, To];

    public override IReadOnlyList<IncludeOption> Includes { get; } =
    [
        Date,
        new("IncludeTime", "Time", ["CREATETIME"]),
        new("IncludeItem", "Item details",
            ["SKUCODE", "ITEMNAME", "ITEMCODE", "MRP", "SALEPRICE", "GSTCODE", "AVGCOSTPRICEWOT", "AVGCOSTPRICEWT", "AVGCOSTPRICETAX",
                "PREVQUANTITY", "AFTERQUANTITY", "CURQUANTITY"], true),
        new("IncludeBranch", "Branch", ["BRANCHNAME"], true),
        CategoryName, SubCategoryName,
        new("IncludeCreatedBy", "Created-By", ["CREATEDBY"]),
        new("IncludeDescription", "Stock Adj. type & Description", ["STOCKADJUSTMENTTYPE", "DESCRIPTION"]),
        Brand, Manufacturer
    ];

    public override IReadOnlyDictionary<string, string> Headers { get; } = new Dictionary<string, string>
    {
        ["PERIODOCITY"] = "Adjustment Date", ["NOCOSTLINES"] = "Lines Without Avg Cost", ["TOTALCPEWOT"] = "Total CP WOT",
        ["TOTALCPWT"] = "Total CP WT", ["TOTALCPTAX"] = "Total CP TAX", ["CREATEDBY"] = "Created By", ["PREVQUANTITY"] = "Prev. Qty",
        ["ADJQUANTITY"] = "Adjusted Qty", ["AFTERQUANTITY"] = "After Adjustment Qty", ["CURQUANTITY"] = "Current Qty",
        ["CREATETIME"] = "Created Time", ["STOCKADJUSTMENTTYPE"] = "Stock Adj. type", ["DESCRIPTION"] = "Stock Adj. description"
    };

    public override ISet<string> NotTotalled => new HashSet<string> { "MRP", "SALEPRICE", "AVGCOSTPRICEWOT", "AVGCOSTPRICEWT", "AVGCOSTPRICETAX" };

    protected override bool CommonLists => true;

    protected override Task<ResultTable> ReadAsync(ReportInput input, ReportContext context)
    {
        var parameters = Parameters(input);
        parameters.Remove("ITEMID");
        parameters["ItemCodeID"] = input.ItemCodeId ?? 0; // This report filters one item code, not the whole item.
        return ReadAsync("USP_RPT_STOCKADJUSTMENT", parameters, context);
    }
}
