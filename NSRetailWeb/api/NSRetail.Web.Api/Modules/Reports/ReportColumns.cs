using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Modules.Reports;

public record ReportColumn(string Name, string Title, string Type, bool Total, bool Hidden);

/// <summary>Column names and totals, following SearchCriteriaBase and frmReportPlaceHolder in the Windows app.</summary>
public static class ReportColumns
{
    private static readonly Dictionary<string, string> CommonHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        ["PERIODOCITY"] = "Period", ["BRANCHNAME"] = "Branch", ["ITEMNAME"] = "Item Name", ["SKUCODE"] = "SKU Code",
        ["GSTCODE"] = "GST Code", ["ITEMCODE"] = "Item Code", ["ISOPENITEM"] = "Is open item", ["CATEGORYNAME"] = "Category",
        ["SUBCATEGORYNAME"] = "Sub Category", ["SNO"] = "SNo", ["COUNTERNAME"] = "Counter", ["BILLNUMBER"] = "Bill Number",
        ["SALEPRICE"] = "Sale Price", ["QUANTITY"] = "Quantity", ["WEIGHTINKGS"] = "Weight In Kgs", ["BILLEDAMOUNT"] = "Billed Amount",
        ["CREATEDBY"] = "User Name", ["CREATEDDATE"] = "Created Date", ["TIME"] = "Time", ["CLASSIFICATIONNAME"] = "Classification",
        ["SUBCLASSIFICATIONNAME"] = "Sub Classification", ["BRANCHCODE"] = "Branch Code", ["COSTPRICEWOT"] = "Cost Price w/o Tax",
        ["COSTPRICETAX"] = "Cost Price Tax", ["COSTPRICEWT"] = "Cost Price with Tax", ["TOTALCOSTPRICEWOT"] = "Total Cost Price w/o Tax",
        ["TOTALCOSTPRICETAX"] = "Total Cost Price Tax", ["TOTALCOSTPRICEWT"] = "Total Cost Price with Tax", ["DEALERNAME"] = "Supplier",
        ["AVGCOSTPRICEWOT"] = "Avg Cost Price w/o Tax", ["AVGCOSTPRICETAX"] = "Avg Cost Price Tax", ["AVGCOSTPRICEWT"] = "Avg Cost Price with Tax",
        ["QTYORWGHTINKGS"] = "Qty or Weight in KG(s)", ["PARENTITEMNAME"] = "Parent Item Name", ["PARENTSKUCODE"] = "Parent SKU Code",
        ["BRANDNAME"] = "Brand", ["MANUFACTURERNAME"] = "Manufacturer", ["VENDORSKUCODE"] = "Vendor SKU"
    };

    private static readonly HashSet<Type> TotalTypes = [typeof(int), typeof(double), typeof(decimal), typeof(float)];

    public static List<ReportColumn> Describe(Report report, ReportInput input, ResultTable table)
    {
        var hidden = report.HiddenColumns(input);
        var headers = report.HeadersFor(input);
        return table.Columns.Select(column => new ReportColumn(column.Name,
            headers.GetValueOrDefault(column.Name) ?? CommonHeaders.GetValueOrDefault(column.Name) ?? column.Name,
            TypeName(column.Type),
            TotalTypes.Contains(column.Type) && !report.NotTotalled.Contains(column.Name),
            hidden.Contains(column.Name) || column.Name.EndsWith("ID", StringComparison.Ordinal))).ToList();
    }

    private static string TypeName(Type type) =>
        type == typeof(DateTime) || type == typeof(DateOnly) ? "date"
        : type == typeof(TimeSpan) ? "time"
        : type == typeof(bool) ? "boolean"
        : TotalTypes.Contains(type) || type == typeof(long) || type == typeof(short) || type == typeof(byte) ? "number"
        : "text";
}