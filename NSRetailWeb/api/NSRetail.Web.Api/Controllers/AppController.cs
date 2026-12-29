using Dapper;
using Microsoft.AspNetCore.Mvc;
using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Controllers;

/// <summary>The fixed header and status bar of every page.</summary>
[Route("api/app")]
public class AppController(CurrentUser user, AccessService access, LookupService lookups, Database database) : SignedInController
{
    [HttpGet("session")]
    public async Task<ActionResult<Session>> GetSession()
    {
        var keys = (await access.GetAsync(user.UserId))!;
        return new Session(new SessionUser(user.UserName, user.FullName, user.Role), user.Database ?? database.MainDatabase,
            await ReadYearsAsync(), ModuleAccess.For(keys));
    }

    /// <summary>The left menu of a module. That of Reports comes from ReportsController.</summary>
    [HttpGet("menu/{moduleId}")]
    public async Task<ActionResult<List<MenuItem>>> GetMenu(string moduleId, [FromServices] ModuleMenus menus) =>
        menus.For(moduleId, (await access.GetAsync(user.UserId))!);

    [HttpPost("refresh")]
    public IActionResult Refresh()
    {
        access.Forget(user.UserId);
        lookups.Clear();
        return Ok();
    }

    [HttpPost("year")]
    public async Task<IActionResult> SelectYear(SelectYearRequest request)
    {
        if (!(await ReadYearsAsync()).Any(year => year.Database == request.Database))
            throw new UserException("That financial year is not available on this server.");
        await SignInCookie.ReplaceAsync(HttpContext, "database", request.Database == database.MainDatabase ? null : request.Database);
        return Ok();
    }

    private async Task<List<FinancialYear>> ReadYearsAsync()
    {
        await using var connection = database.Connect();
        return (await connection.QueryAsync<FinancialYear>(
            "SELECT DATABASENAME AS [Database], DISPLAYNAME AS Title FROM CONNECTIONINFO WHERE HAS_DBACCESS(DATABASENAME) = 1 ORDER BY DISPLAYORDER")).ToList();
    }
}
