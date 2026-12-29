using Microsoft.AspNetCore.Mvc;
using NSRetail.Web.Api.Core;
using NSRetail.Web.Api.Modules.Admin;

namespace NSRetail.Web.Api.Controllers;

[Route("api/admin/tax")]
[RequireModule("admin", "Admin")]
[RequireAccess(AdminKeys.Tax + Can.View)]
public class TaxController(MasterService masters) : SignedInController
{
    [HttpGet]
    public async Task<ActionResult<ReportRun>> GetTaxes(CancellationToken cancel) => await masters.TaxesAsync(cancel);

    [HttpPost, RequireAccess(AdminKeys.Tax + Can.Create)]
    public async Task<ActionResult<SavedEntry>> Create(TaxInput input) => await masters.SaveTaxAsync(0, input);

    [HttpPut("{id:int:min(1)}"), RequireAccess(AdminKeys.Tax + Can.Update)]
    public async Task<ActionResult<SavedEntry>> Update(int id, TaxInput input) => await masters.SaveTaxAsync(id, input);

    [HttpDelete("{id:int}"), RequireAccess(AdminKeys.Tax + Can.Delete)]
    public async Task<IActionResult> Delete(int id)
    {
        await masters.DeleteTaxAsync(id);
        return Ok();
    }
}
