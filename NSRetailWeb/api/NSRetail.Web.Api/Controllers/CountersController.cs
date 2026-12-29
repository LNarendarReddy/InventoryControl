using Microsoft.AspNetCore.Mvc;
using NSRetail.Web.Api.Core;
using NSRetail.Web.Api.Modules.Admin;

namespace NSRetail.Web.Api.Controllers;

[Route("api/admin/counters")]
[RequireModule("admin", "Admin")]
[RequireAccess(AdminKeys.Counter + Can.View)]
public class CountersController(CounterService counters) : SignedInController
{
    [HttpGet]
    public async Task<ActionResult<ReportRun>> GetCounters(CancellationToken cancel) => await counters.ListAsync(cancel);

    /// <param name="id">0 for a new counter.</param>
    [HttpGet("{id:int}/form")]
    public async Task<ActionResult<CounterForm>> GetForm(int id) => await counters.FormAsync(id);

    [HttpPost, RequireAccess(AdminKeys.Counter + Can.Create)]
    public async Task<ActionResult<SavedEntry>> Create(CounterInput input) => await counters.SaveAsync(0, input);

    [HttpPut("{id:int:min(1)}"), RequireAccess(AdminKeys.Counter + Can.Update)]
    public async Task<ActionResult<SavedEntry>> Update(int id, CounterInput input) => await counters.SaveAsync(id, input);

    [HttpDelete("{id:int}"), RequireAccess(AdminKeys.Counter + Can.Delete)]
    public async Task<IActionResult> Delete(int id)
    {
        await counters.DeleteAsync(id);
        return Ok();
    }

    [HttpGet("{id:int}/payment-modes"), RequireAccess(AdminKeys.Counter + Can.Update)]
    public async Task<ActionResult<CounterModes>> GetPaymentModes(int id) => await counters.ModesAsync(id);

    [HttpPut("{id:int:min(1)}/payment-modes"), RequireAccess(AdminKeys.Counter + Can.Update)]
    public async Task<IActionResult> SavePaymentModes(int id, CounterModesInput input)
    {
        await counters.SaveModesAsync(id, input);
        return Ok();
    }

    [HttpPost("{id:int}/clear-hdd-number"), RequireAccess(AdminKeys.ClearHddNumber)]
    public async Task<IActionResult> ClearHddNumber(int id, ClearHddInput input)
    {
        await counters.ClearHddNumberAsync(id, input);
        return Ok();
    }
}
