using Microsoft.AspNetCore.Mvc;
using NSRetail.Web.Api.Core;
using NSRetail.Web.Api.Modules.Admin;

namespace NSRetail.Web.Api.Controllers;

[Route("api/admin/sync-status")]
[RequireModule("admin", "Admin")]
[RequireAccess(AdminKeys.SyncStatus + Can.View)]
public class SyncStatusController(SystemService system) : SignedInController
{
    [HttpGet]
    public async Task<ActionResult<ReportRun>> GetStatus(CancellationToken cancel) => await system.SyncStatusAsync(cancel);

    [HttpDelete("{locationId:int}"), RequireAccess(AdminKeys.SyncStatus + Can.Delete)]
    public async Task<IActionResult> Delete(int locationId)
    {
        await system.DeleteSyncStatusAsync(locationId);
        return Ok();
    }
}
