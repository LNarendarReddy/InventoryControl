using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Modules.Reports.Definitions;

/// <summary>Same as ucSaleByMOP in the Windows app.</summary>
public class SaleByPaymentMethod : Report
{
    public override string Id => "stock.transaction-reports.day-sale-by-payment-method";
    public override string Title => "Day sale by Payment Method";

    public override IReadOnlyList<Filter> Filters { get; } =
    [
        new("branches", "Branch", FilterKind.Branches),
        new("fromDate", "From Date", FilterKind.Date) { DefaultDays = -7 },
        new("toDate", "To Date", FilterKind.Date)
    ];

    public override IReadOnlyDictionary<string, string> Headers { get; } = new Dictionary<string, string>
        { ["MOPNAME"] = "Payment Method", ["BILLDATE"] = "Bill Date", ["AMOUNT"] = "Paid Amount" };

    protected override Task<ResultTable> ReadAsync(ReportInput input, ReportContext context) =>
        context.Database.ReadProcedureAsync("USP_RPT_DAYSALE_BY_MOP",
            new { BranchIDs = Join(input.Branches, 500), FromDate = input.From, ToDate = input.To }, context.User.Database, context.Cancel);
}
