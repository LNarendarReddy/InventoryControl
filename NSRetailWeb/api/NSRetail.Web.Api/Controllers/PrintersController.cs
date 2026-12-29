using Microsoft.AspNetCore.Mvc;
using NSRetail.Web.Api.Core;
using NSRetail.Web.Api.Modules.Admin;

namespace NSRetail.Web.Api.Controllers;

/// <summary>The printers of the signed-in user.</summary>
[Route("api/admin/printers")]
[RequireModule("admin", "Admin")]
[RequireAccess(AdminKeys.Printers)]
public class PrintersController(MasterService masters) : SignedInController
{
    [HttpGet]
    public async Task<ActionResult<ReportRun>> GetPrinters(CancellationToken cancel) => await masters.PrintersAsync(cancel);

    /// <summary>The printer types.</summary>
    [HttpGet("form-lists")]
    public async Task<ActionResult<List<Entry>>> GetFormLists() => await masters.PrinterTypesAsync();

    [HttpPost]
    public async Task<ActionResult<SavedEntry>> Create(PrinterInput input) => await masters.SavePrinterAsync(0, input);

    [HttpPut("{id:int:min(1)}")]
    public async Task<ActionResult<SavedEntry>> Update(int id, PrinterInput input) => await masters.SavePrinterAsync(id, input);
}
