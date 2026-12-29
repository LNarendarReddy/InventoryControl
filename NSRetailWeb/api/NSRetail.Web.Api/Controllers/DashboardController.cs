using Microsoft.AspNetCore.Mvc;
using NSRetail.Web.Api.Core;
using NSRetail.Web.Api.Modules.Dashboard;

namespace NSRetail.Web.Api.Controllers;

/// <summary>The first page after sign-in.</summary>
[Route("api/dashboard")]
[RequireModule("dashboard", "the dashboard")]
public class DashboardController(DashboardService dashboard) : SignedInController
{
    [HttpGet("status")]
    public async Task<ActionResult<DashboardStatus>> GetStatus(CancellationToken cancel) => await dashboard.StatusAsync(cancel);

    [HttpGet("branches")]
    public async Task<ActionResult<List<Branch>>> GetBranches() => await dashboard.BranchesAsync();

    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummary>> GetSummary([FromQuery] DashboardFilter filter, CancellationToken cancel) =>
        await dashboard.SummaryAsync(filter, cancel);

    [HttpGet("items")]
    public async Task<ActionResult<DashboardItemList>> GetItems([FromQuery] DashboardFilter filter, CancellationToken cancel, int top = 20) =>
        await dashboard.ItemsAsync(filter, top, cancel);

    [HttpGet("groups")]
    public async Task<ActionResult<DashboardGroups>> GetGroups([FromQuery] DashboardFilter filter, CancellationToken cancel) =>
        await dashboard.GroupsAsync(filter, cancel);

    [HttpGet("today")]
    public async Task<ActionResult<TodaySales>> GetToday(CancellationToken cancel) => await dashboard.TodayAsync(cancel);
}
