using System.Data;
using Dapper;
using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Modules.Dashboard;

public record DashboardStatus(DateTime? FirstDate, DateTime? DataTill, DateTime? CompletedDate);

public class DashboardDay
{
    public DateTime SummaryDate { get; init; }
    public bool Previous { get; init; }
    public decimal PurchaseAvgCost { get; init; }
    public decimal PurchaseLatestCost { get; init; }
    public decimal DispatchAvgCost { get; init; }
    public decimal DispatchLatestCost { get; init; }
    public decimal SaleAvgCost { get; init; }
    public decimal SaleLatestCost { get; init; }
    public decimal SaleValue { get; init; }
    public int BillCount { get; init; }
}

public class DashboardBranch
{
    public int BranchId { get; init; }
    public string BranchName { get; init; } = "";
    public decimal InwardAvgCost { get; init; }
    public decimal InwardLatestCost { get; init; }
    public decimal SaleAvgCost { get; init; }
    public decimal SaleLatestCost { get; init; }
    public decimal SaleValue { get; init; }
    public decimal PreviousSaleValue { get; init; }
    public int BillCount { get; init; }
    public int PendingBillCount { get; init; }
    public decimal PendingValue { get; init; }
    public DateTime? PendingSince { get; init; }
}

public class DashboardCategory
{
    public int CategoryId { get; init; }
    public string CategoryName { get; init; } = "";
    public decimal SaleValue { get; init; }
    public decimal PreviousSaleValue { get; init; }
}

public class DashboardItem
{
    public int ItemId { get; init; }
    public string? SkuCode { get; init; }
    public string? ItemName { get; init; }
    public string? CategoryName { get; init; }
    public decimal SaleQuantity { get; init; }
    public decimal SaleValue { get; init; }
}

public class TodayBranch
{
    public int BranchId { get; init; }
    public string BranchName { get; init; } = "";
    public int BillCount { get; init; }
    public decimal SaleValue { get; init; }
    public DateTime LastBill { get; init; }
}

public class TodayPayment
{
    public string MopName { get; init; } = "";
    public decimal MopValue { get; init; }
}

/// <summary>
/// The first page after sign-in. Everything except today's sales comes from the DASHBOARD tables, which the job
/// "NSRetail - Dashboard Data" fills every morning. It always reads the main database, not an older financial year.
/// </summary>
public class DashboardModule : IWebModule
{
    private const int TimeoutSeconds = 120;

    public string RoutePrefix => "/dashboard";

    public void AddServices(IServiceCollection services) { }

    public void MapEndpoints(RouteGroupBuilder group)
    {
        group.RequireModule("dashboard", "the dashboard");

        group.MapGet("/status", async (Database database, CancellationToken cancel) =>
        {
            await using var connection = database.Connect();
            return await connection.QuerySingleAsync<DashboardStatus>(Procedure("USP_R_DASHBOARDSTATUS", null, cancel));
        });

        group.MapGet("/summary", async (DateOnly from, DateOnly to, Database database, CancellationToken cancel) =>
        {
            await using var connection = database.Connect();
            using var sets = await connection.QueryMultipleAsync(Procedure("USP_R_DASHBOARD", Dates(from, to), cancel));
            return new
            {
                days = (await sets.ReadAsync<DashboardDay>()).ToList(),
                branches = (await sets.ReadAsync<DashboardBranch>()).ToList(),
                categories = (await sets.ReadAsync<DashboardCategory>()).ToList()
            };
        });

        group.MapGet("/items", async (DateOnly from, DateOnly to, Database database, CancellationToken cancel) =>
        {
            await using var connection = database.Connect();
            return (await connection.QueryAsync<DashboardItem>(Procedure("USP_R_DASHBOARDITEMS", Dates(from, to), cancel))).ToList();
        });

        group.MapGet("/today", async (Database database, CancellationToken cancel) =>
        {
            await using var connection = database.Connect();
            using var sets = await connection.QueryMultipleAsync(Procedure("USP_R_DASHBOARDTODAY", null, cancel));
            return new
            {
                branches = (await sets.ReadAsync<TodayBranch>()).ToList(),
                payments = (await sets.ReadAsync<TodayPayment>()).ToList(),
                readAt = DateTime.Now
            };
        });
    }

    private static object Dates(DateOnly from, DateOnly to) => new
    {
        FromDate = from.ToDateTime(TimeOnly.MinValue), ToDate = to.ToDateTime(TimeOnly.MinValue)
    };

    private static CommandDefinition Procedure(string name, object? parameters, CancellationToken cancel) =>
        new(name, parameters, commandTimeout: TimeoutSeconds, commandType: CommandType.StoredProcedure, cancellationToken: cancel);
}
