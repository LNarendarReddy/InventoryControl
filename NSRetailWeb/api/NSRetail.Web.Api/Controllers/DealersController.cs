using Microsoft.AspNetCore.Mvc;
using NSRetail.Web.Api.Core;
using NSRetail.Web.Api.Modules.Admin;

namespace NSRetail.Web.Api.Controllers;

[Route("api/admin/dealers")]
[RequireModule("admin", "Admin")]
[RequireAccess(AdminKeys.Dealer + Can.View)]
public class DealersController(DealerService dealers) : SignedInController
{
    /// <param name="status">active, inactive or all.</param>
    [HttpGet]
    public async Task<ActionResult<ReportRun>> GetDealers(string? status, CancellationToken cancel) => await dealers.ListAsync(status, cancel);

    [HttpGet("form-lists")]
    public async Task<ActionResult<DealerFormLists>> GetFormLists() => await dealers.FormListsAsync();

    [HttpPost, RequireAccess(AdminKeys.Dealer + Can.Create)]
    public async Task<ActionResult<SavedEntry>> Create(DealerInput input) => await dealers.SaveAsync(0, input);

    [HttpPut("{id:int:min(1)}"), RequireAccess(AdminKeys.Dealer + Can.Update)]
    public async Task<ActionResult<SavedEntry>> Update(int id, DealerInput input) => await dealers.SaveAsync(id, input);

    [HttpDelete("{id:int}"), RequireAccess(AdminKeys.Dealer + Can.Delete)]
    public async Task<IActionResult> Delete(int id)
    {
        await dealers.DeleteAsync(id);
        return Ok();
    }

    [HttpPost("{id:int}/undelete"), RequireAccess(AdminKeys.Dealer + Can.Delete)]
    public async Task<IActionResult> Undelete(int id)
    {
        await dealers.UndeleteAsync(id);
        return Ok();
    }

    [HttpGet("{id:int}/items"), RequireAccess(AdminKeys.Dealer + Can.Update)]
    public async Task<ActionResult<List<DealerItem>>> GetItems(int id) => await dealers.ItemsAsync(id);

    [HttpGet("{id:int}/items/find"), RequireAccess(AdminKeys.Dealer + Can.Update)]
    public async Task<ActionResult<List<DealerItem>>> FindItems(int id, string? search) => await dealers.FindItemsAsync(id, search);

    [HttpPost("{id:int}/items"), RequireAccess(AdminKeys.Dealer + Can.Update)]
    public async Task<ActionResult<SavedEntry>> AddItem(int id, DealerItemInput input) => await dealers.AddItemAsync(id, input.ItemId);

    [HttpDelete("{id:int}/items/{mapId:int}"), RequireAccess(AdminKeys.Dealer + Can.Update)]
    public async Task<IActionResult> RemoveItem(int id, int mapId)
    {
        await dealers.RemoveItemAsync(id, mapId);
        return Ok();
    }
}
