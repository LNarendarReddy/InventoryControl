using Microsoft.AspNetCore.Mvc;
using NSRetail.Web.Api.Core;
using NSRetail.Web.Api.Modules.Admin;

namespace NSRetail.Web.Api.Controllers;

[Route("api/admin/units")]
[RequireModule("admin", "Admin")]
[RequireAccess(AdminKeys.Unit + Can.View)]
public class UnitsController(MasterService masters) : SignedInController
{
    [HttpGet]
    public async Task<ActionResult<ReportRun>> GetUnits(CancellationToken cancel) => await masters.UnitsAsync(cancel);

    /// <summary>The units to choose a base unit from.</summary>
    [HttpGet("form-lists")]
    public async Task<ActionResult<List<Entry>>> GetFormLists() => await masters.UnitEntriesAsync();

    [HttpPost, RequireAccess(AdminKeys.Unit + Can.Create)]
    public async Task<ActionResult<SavedEntry>> Create(UnitInput input) => await masters.SaveUnitAsync(0, input);

    [HttpPut("{id:int:min(1)}"), RequireAccess(AdminKeys.Unit + Can.Update)]
    public async Task<ActionResult<SavedEntry>> Update(int id, UnitInput input) => await masters.SaveUnitAsync(id, input);

    [HttpDelete("{id:int}"), RequireAccess(AdminKeys.Unit + Can.Delete)]
    public async Task<IActionResult> Delete(int id)
    {
        await masters.DeleteUnitAsync(id);
        return Ok();
    }
}
