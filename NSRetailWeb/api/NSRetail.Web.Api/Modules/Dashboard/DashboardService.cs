using System.Data;
using Dapper;
using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Modules.Dashboard;

/// <summary>
/// Reads the dashboard. Everything except today's sales comes from the DASHBOARD tables, which the job
/// "NSRetail - Dashboard Data" fills every morning. It always reads the main database, not an older financial year.
/// </summary>
public class DashboardService(Database database, LookupService lookups)
{
    private const int TimeoutSeconds = 120;
    private const int Warehouse = 45;
    // Test, old and damage locations, which the dashboard leaves out.
    private static readonly int[] LeftOut = [91, 92, 97, 100, 103];

    public async Task<DashboardStatus> StatusAsync(CancellationToken cancel)
    {
        await using var connection = database.Connect();
        return await connection.QuerySingleAsync<DashboardStatus>(Procedure("USP_R_DASHBOARDSTATUS", null, cancel));
    }

    public async Task<List<Branch>> BranchesAsync() =>
        (await lookups.BranchesAsync(null, includeDeleted: false)).Where(branch => !LeftOut.Contains(branch.Id))
            .OrderBy(branch => branch.IsWarehouse).ThenBy(branch => branch.Name).ToList();

    public async Task<DashboardSummary> SummaryAsync(DashboardFilter filter, CancellationToken cancel)
    {
        await using var connection = database.Connect();
        DashboardSummary summary;
        await using (var sets = await connection.QueryMultipleAsync(Procedure("USP_R_DASHBOARD", Parameters(filter, filter.Branch), cancel)))
        {
            summary = new DashboardSummary
            {
                Days = (await sets.ReadAsync<DashboardDay>()).ToList(),
                Branches = (await sets.ReadAsync<DashboardBranch>()).ToList(),
                Categories = (await sets.ReadAsync<DashboardCategory>()).ToList()
            };
        }
        if (filter.Branch == Warehouse) return summary;

        // The first result has the days, for the warehouse alone too.
        var warehouse = filter.Branch is null
            ? (await connection.QueryAsync<DashboardDay>(Procedure("USP_R_DASHBOARD", Parameters(filter, Warehouse), cancel))).ToDictionary(day => day.SummaryDate)
            : [];
        foreach (var day in summary.Days)
        {
            var own = warehouse.GetValueOrDefault(day.SummaryDate);
            day.BranchPurchaseAvgCost = day.PurchaseAvgCost - (own?.PurchaseAvgCost ?? 0);
            day.BranchPurchaseLatestCost = day.PurchaseLatestCost - (own?.PurchaseLatestCost ?? 0);
        }
        return summary;
    }

    public async Task<DashboardItemList> ItemsAsync(DashboardFilter filter, int top, CancellationToken cancel)
    {
        await using var connection = database.Connect();
        var parameters = new DynamicParameters(Parameters(filter, filter.Branch));
        parameters.Add("Top", Math.Clamp(top, 1, 1000));
        var items = (await connection.QueryAsync<DashboardItem>(Procedure("USP_R_DASHBOARDITEMS", parameters, cancel))).ToList();
        return new DashboardItemList { Total = items.FirstOrDefault()?.TotalSaleValue ?? 0, Items = items };
    }

    public async Task<DashboardGroups> GroupsAsync(DashboardFilter filter, CancellationToken cancel)
    {
        await using var connection = database.Connect();
        await using var sets = await connection.QueryMultipleAsync(Procedure("USP_R_DASHBOARDGROUPS", Parameters(filter, filter.Branch), cancel));
        return new DashboardGroups
        {
            Brands = (await sets.ReadAsync<DashboardGroup>()).ToList(),
            Manufacturers = (await sets.ReadAsync<DashboardGroup>()).ToList(),
            Classifications = (await sets.ReadAsync<DashboardGroup>()).ToList(),
            SubClassifications = (await sets.ReadAsync<DashboardGroup>()).ToList()
        };
    }

    public async Task<TodaySales> TodayAsync(CancellationToken cancel)
    {
        await using var connection = database.Connect();
        await using var sets = await connection.QueryMultipleAsync(Procedure("USP_R_DASHBOARDTODAY", null, cancel));
        return new TodaySales
        {
            Branches = (await sets.ReadAsync<TodayBranch>()).ToList(),
            Payments = (await sets.ReadAsync<TodayPayment>()).ToList(),
            Refunds = (await sets.ReadAsync<TodayRefund>()).ToList(),
            ReadAt = DateTime.Now
        };
    }

    private static object Parameters(DashboardFilter filter, int? branch) => new
    {
        FromDate = filter.From.ToDateTime(TimeOnly.MinValue), ToDate = filter.To.ToDateTime(TimeOnly.MinValue), BranchID = branch
    };

    private static CommandDefinition Procedure(string name, object? parameters, CancellationToken cancel) =>
        new(name, parameters, commandTimeout: TimeoutSeconds, commandType: CommandType.StoredProcedure, cancellationToken: cancel);
}
