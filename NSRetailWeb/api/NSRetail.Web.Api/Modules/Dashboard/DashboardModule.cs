using System.Data;
using System.Text.Json.Serialization;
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
    /// <summary>Stock entry made at the branches, without that of the warehouse.</summary>
    public decimal BranchPurchaseAvgCost { get; set; }
    public decimal BranchPurchaseLatestCost { get; set; }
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
    /// <summary>Sales of all items, also of those not in the list.</summary>
    [JsonIgnore] public decimal TotalSaleValue { get; init; }
}

/// <summary>A brand, manufacturer, classification or sub classification.</summary>
public class DashboardGroup
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public string? ParentName { get; init; }
    public decimal SaleValue { get; init; }
    public decimal PreviousSaleValue { get; init; }
}

public class TodayBranch
{
    public int BranchId { get; init; }
    public string BranchName { get; init; } = "";
    public int BillCount { get; init; }
    /// <summary>Bill amount with tax.</summary>
    public decimal SaleValue { get; init; }
    public decimal TaxValue { get; init; }
    public DateTime LastBill { get; init; }
}

public class TodayRefund
{
    public int BranchId { get; init; }
    public int RefundCount { get; init; }
    public decimal RefundValue { get; init; }
}

public class TodayPayment
{
    public int BranchId { get; init; }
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
    private const int Warehouse = 45;
    // Test, old and damage locations, which the dashboard leaves out.
    private static readonly int[] LeftOut = [91, 92, 97, 100, 103];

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

        group.MapGet("/branches", async (LookupService lookups) =>
            (await lookups.BranchesAsync(null, includeDeleted: false)).Where(branch => !LeftOut.Contains(branch.Id))
                .OrderBy(branch => branch.IsWarehouse).ThenBy(branch => branch.Name).Select(branch => new { branch.Id, branch.Name, branch.IsWarehouse }));

        // Without a branch the figures cover the whole company.
        group.MapGet("/summary", async (DateOnly from, DateOnly to, int? branch, Database database, CancellationToken cancel) =>
        {
            await using var connection = database.Connect();
            List<DashboardDay> days;
            List<DashboardBranch> branches;
            List<DashboardCategory> categories;
            await using (var sets = await connection.QueryMultipleAsync(Procedure("USP_R_DASHBOARD", Filters(from, to, branch), cancel)))
            {
                days = (await sets.ReadAsync<DashboardDay>()).ToList();
                branches = (await sets.ReadAsync<DashboardBranch>()).ToList();
                categories = (await sets.ReadAsync<DashboardCategory>()).ToList();
            }
            // The first result has the days, for the warehouse alone too.
            var warehouse = branch is null
                ? (await connection.QueryAsync<DashboardDay>(Procedure("USP_R_DASHBOARD", Filters(from, to, Warehouse), cancel))).ToDictionary(day => day.SummaryDate)
                : [];
            foreach (var day in days.Where(_ => branch != Warehouse))
            {
                var own = warehouse.GetValueOrDefault(day.SummaryDate);
                day.BranchPurchaseAvgCost = day.PurchaseAvgCost - (own?.PurchaseAvgCost ?? 0);
                day.BranchPurchaseLatestCost = day.PurchaseLatestCost - (own?.PurchaseLatestCost ?? 0);
            }
            return new { days, branches, categories };
        });

        group.MapGet("/items", async (DateOnly from, DateOnly to, int? branch, int top, Database database, CancellationToken cancel) =>
        {
            await using var connection = database.Connect();
            var filters = new DynamicParameters(Filters(from, to, branch));
            filters.Add("Top", Math.Clamp(top, 1, 1000));
            var items = (await connection.QueryAsync<DashboardItem>(Procedure("USP_R_DASHBOARDITEMS", filters, cancel))).ToList();
            return new { total = items.FirstOrDefault()?.TotalSaleValue ?? 0, items };
        });

        group.MapGet("/groups", async (DateOnly from, DateOnly to, int? branch, Database database, CancellationToken cancel) =>
        {
            await using var connection = database.Connect();
            using var sets = await connection.QueryMultipleAsync(Procedure("USP_R_DASHBOARDGROUPS", Filters(from, to, branch), cancel));
            return new
            {
                brands = (await sets.ReadAsync<DashboardGroup>()).ToList(),
                manufacturers = (await sets.ReadAsync<DashboardGroup>()).ToList(),
                classifications = (await sets.ReadAsync<DashboardGroup>()).ToList(),
                subClassifications = (await sets.ReadAsync<DashboardGroup>()).ToList()
            };
        });

        group.MapGet("/today", async (Database database, CancellationToken cancel) =>
        {
            await using var connection = database.Connect();
            using var sets = await connection.QueryMultipleAsync(Procedure("USP_R_DASHBOARDTODAY", null, cancel));
            return new
            {
                branches = (await sets.ReadAsync<TodayBranch>()).ToList(),
                payments = (await sets.ReadAsync<TodayPayment>()).ToList(),
                refunds = (await sets.ReadAsync<TodayRefund>()).ToList(),
                readAt = DateTime.Now
            };
        });
    }

    private static object Filters(DateOnly from, DateOnly to, int? branch) => new
    {
        FromDate = from.ToDateTime(TimeOnly.MinValue), ToDate = to.ToDateTime(TimeOnly.MinValue), BranchID = branch
    };

    private static CommandDefinition Procedure(string name, object? parameters, CancellationToken cancel) =>
        new(name, parameters, commandTimeout: TimeoutSeconds, commandType: CommandType.StoredProcedure, cancellationToken: cancel);
}
