using Microsoft.AspNetCore.Mvc;
using NSRetail.Web.Api.Core;
using NSRetail.Web.Api.Modules.Admin;

namespace NSRetail.Web.Api.Controllers;

[Route("api/admin/maintenance")]
[RequireModule("admin", "Admin")]
public class MaintenanceController(SystemService system) : SignedInController
{
    [HttpPost("clear-test-sales"), RequireAccess(AdminKeys.ClearTestSales)]
    public async Task<ActionResult<TaskOutput>> ClearTestSales() => await system.ClearTestSalesAsync();

    [HttpPost("clear-procedure-cache"), RequireAccess(AdminKeys.ClearProcedureCache)]
    public async Task<IActionResult> ClearProcedureCache()
    {
        await system.ClearProcedureCacheAsync();
        return Ok();
    }
}
