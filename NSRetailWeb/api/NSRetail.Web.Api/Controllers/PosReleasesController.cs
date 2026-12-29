using Microsoft.AspNetCore.Mvc;
using NSRetail.Web.Api.Core;
using NSRetail.Web.Api.Modules.Admin;

namespace NSRetail.Web.Api.Controllers;

[Route("api/admin/pos-releases")]
[RequireModule("admin", "Admin")]
[RequireAccess(AdminKeys.PosRelease + Can.View)]
public class PosReleasesController(SystemService system) : SignedInController
{
    [HttpGet]
    public async Task<ActionResult<PosReleases>> GetReleases(CancellationToken cancel) => await system.PosReleasesAsync(cancel);

    /// <summary>As in the Windows app, everyone who may open the screen can release.</summary>
    [HttpPost]
    public async Task<ActionResult<ReleasedCounters>> Release(PosReleaseInput input) => await system.ReleasePosAsync(input);
}
