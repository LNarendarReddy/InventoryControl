using Microsoft.AspNetCore.Mvc;
using NSRetail.Web.Api.Core;
using NSRetail.Web.Api.Modules.Admin;

namespace NSRetail.Web.Api.Controllers;

/// <summary>Tells the Admin pages which buttons to show. Every request is checked again.</summary>
[Route("api/admin")]
[RequireModule("admin", "Admin")]
public class AdminController(CurrentUser user, AccessService access, EditableLists lists) : SignedInController
{
    [HttpGet]
    public async Task<ActionResult<AdminRights>> GetRights()
    {
        var keys = (await access.GetAsync(user.UserId))!;
        ScreenRights Rights(string key) => new(AccessService.Has(keys, key + Can.Create), AccessService.Has(keys, key + Can.Update), AccessService.Has(keys, key + Can.Delete));
        return new AdminRights(new Dictionary<string, ScreenRights>
        {
            ["branch.branches"] = Rights(AdminKeys.Branch), ["branch.counters"] = Rights(AdminKeys.Counter), ["supplier.dealers"] = Rights(AdminKeys.Dealer),
            ["other.modes-of-payment"] = Rights(AdminKeys.PaymentMode), ["other.units"] = Rights(AdminKeys.Unit), ["other.tax"] = Rights(AdminKeys.Tax),
            ["sync.sync-status"] = Rights(AdminKeys.SyncStatus)
        }, AccessService.Has(keys, AdminKeys.ClearHddNumber));
    }

    /// <summary>Excel of any Admin list. A list is held only for the user who opened it.</summary>
    [HttpPost("results/{resultId}/excel")]
    public IActionResult ExportToExcel(string resultId, ExportRequest request) =>
        File(lists.Excel(resultId, request), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "List.xlsx");
}
