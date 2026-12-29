using Microsoft.AspNetCore.Mvc;
using NSRetail.Web.Api.Core;
using NSRetail.Web.Api.Modules.Admin;

namespace NSRetail.Web.Api.Controllers;

[Route("api/admin/payment-modes")]
[RequireModule("admin", "Admin")]
[RequireAccess(AdminKeys.PaymentMode + Can.View)]
public class PaymentModesController(MasterService masters) : SignedInController
{
    [HttpGet]
    public async Task<ActionResult<ReportRun>> GetPaymentModes(CancellationToken cancel) => await masters.PaymentModesAsync(cancel);

    [HttpPost, RequireAccess(AdminKeys.PaymentMode + Can.Create)]
    public async Task<ActionResult<SavedEntry>> Create(PaymentModeInput input) => await masters.SavePaymentModeAsync(0, input);

    [HttpPut("{id:int:min(1)}"), RequireAccess(AdminKeys.PaymentMode + Can.Update)]
    public async Task<ActionResult<SavedEntry>> Update(int id, PaymentModeInput input) => await masters.SavePaymentModeAsync(id, input);

    [HttpDelete("{id:int}"), RequireAccess(AdminKeys.PaymentMode + Can.Delete)]
    public async Task<IActionResult> Delete(int id)
    {
        await masters.DeletePaymentModeAsync(id);
        return Ok();
    }
}
