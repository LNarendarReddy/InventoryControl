using Microsoft.AspNetCore.Mvc;
using NSRetail.Web.Api.Core;
using NSRetail.Web.Api.Modules.Reports;

namespace NSRetail.Web.Api.Controllers;

/// <summary>All reports. Each report is a class in Modules/Reports/Definitions, so a new one needs no new action here.</summary>
[Route("api/reports")]
[RequireModule("reports", "reports")]
public class ReportsController(ReportService reports) : SignedInController
{
    [HttpGet("menu")]
    public async Task<ActionResult<List<MenuItem>>> GetMenu() => await reports.MenuAsync();

    [HttpGet("items")]
    public async Task<ActionResult<List<ItemCode>>> FindItems(string? search) => await reports.FindItemsAsync(search);

    /// <summary>Filters, F3 options and lists of one report.</summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<ReportDefinition>> GetReport(string id, CancellationToken cancel) => await reports.DefinitionAsync(id, cancel);

    [HttpPost("{id}/run")]
    public async Task<ActionResult<ReportRun>> Run(string id, ReportInput input, CancellationToken cancel) => await reports.RunAsync(id, input, cancel);

    [HttpPost("results/{resultId}/excel")]
    public IActionResult ExportToExcel(string resultId, ExportRequest request)
    {
        var (content, name) = reports.Excel(resultId, request);
        return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", name);
    }
}
