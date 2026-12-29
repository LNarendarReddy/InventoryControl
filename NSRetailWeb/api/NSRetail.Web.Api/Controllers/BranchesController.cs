using Microsoft.AspNetCore.Mvc;
using NSRetail.Web.Api.Core;
using NSRetail.Web.Api.Modules.Admin;

namespace NSRetail.Web.Api.Controllers;

[Route("api/admin/branches")]
[RequireModule("admin", "Admin")]
[RequireAccess(AdminKeys.Branch + Can.View)]
public class BranchesController(BranchService branches) : SignedInController
{
    [HttpGet]
    public async Task<ActionResult<ReportRun>> GetBranches(CancellationToken cancel) => await branches.ListAsync(cancel);

    [HttpGet("form-lists")]
    public async Task<ActionResult<BranchFormLists>> GetFormLists() => await branches.FormListsAsync();

    [HttpPost, RequireAccess(AdminKeys.Branch + Can.Create)]
    public async Task<ActionResult<SavedEntry>> Create(BranchInput input) => await branches.SaveAsync(0, input);

    [HttpPut("{id:int:min(1)}"), RequireAccess(AdminKeys.Branch + Can.Update)]
    public async Task<ActionResult<SavedEntry>> Update(int id, BranchInput input) => await branches.SaveAsync(id, input);

    [HttpDelete("{id:int}"), RequireAccess(AdminKeys.Branch + Can.Delete)]
    public async Task<IActionResult> Delete(int id)
    {
        await branches.DeleteAsync(id);
        return Ok();
    }

    /// <summary>The Windows app offers this and the stock dispatch status to everyone who sees the list. Here they need the right to edit branches.</summary>
    [HttpPost("{id:int}/stock-counting"), RequireAccess(AdminKeys.Branch + Can.Update)]
    public async Task<IActionResult> StartStockCounting(int id)
    {
        await branches.StartStockCountingAsync(id);
        return Ok();
    }

    [HttpPost("{id:int}/stock-dispatch/{state:regex(^(enable|disable)$)}"), RequireAccess(AdminKeys.Branch + Can.Update)]
    public async Task<IActionResult> SetStockDispatch(int id, string state)
    {
        await branches.SetStockDispatchAsync(id, state == "enable");
        return Ok();
    }
}
