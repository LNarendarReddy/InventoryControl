using Microsoft.AspNetCore.Mvc;
using NSRetail.Web.Api.Core;
using NSRetail.Web.Api.Modules.UserAccess;

namespace NSRetail.Web.Api.Controllers;

[Route("api/users")]
[RequireModule("user-access", "User Access")]
[RequireAccess(UserAccessKeys.Users)]
public class UsersController(UserService users, AccessListService accessLists) : SignedInController
{
    /// <param name="status">active, inactive or all.</param>
    [HttpGet]
    public async Task<ActionResult<ReportRun>> GetUsers(string? status, CancellationToken cancel) => await users.ListAsync(status, cancel);

    [HttpPost("results/{resultId}/excel")]
    public IActionResult ExportToExcel(string resultId, ExportRequest request) =>
        File(users.Excel(resultId, request), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Users.xlsx");

    [HttpGet("form-lists")]
    public async Task<ActionResult<UserFormLists>> GetFormLists() => await users.FormListsAsync();

    [HttpPost, RequireAccess(UserAccessKeys.CreateUser)]
    public async Task<ActionResult<SavedUser>> Create(UserInput input) => await users.CreateAsync(input);

    [HttpPut("{id:int}"), RequireAccess(UserAccessKeys.UpdateUser)]
    public async Task<ActionResult<SavedUser>> Update(int id, UserInput input) => await users.UpdateAsync(id, input);

    [HttpDelete("{id:int}"), RequireAccess(UserAccessKeys.DeleteUser)]
    public async Task<IActionResult> Delete(int id)
    {
        await users.DeleteAsync(id);
        return Ok();
    }

    /// <summary>The Windows app lets everyone who sees the list do this. Here it needs the right to edit users.</summary>
    [HttpPost("{id:int}/reset-password"), RequireAccess(UserAccessKeys.UpdateUser)]
    public async Task<ActionResult<PasswordReset>> ResetPassword(int id) => await users.ResetPasswordAsync(id);

    [HttpGet("{id:int}/access"), RequireAccess(UserAccessKeys.EditUserAccess)]
    public async Task<ActionResult<AccessList>> GetAccess(int id) => await accessLists.ForUserAsync(id);

    [HttpPut("{id:int}/access"), RequireAccess(UserAccessKeys.EditUserAccess)]
    public async Task<IActionResult> SaveAccess(int id, AccessChange change)
    {
        await accessLists.SaveForUserAsync(id, change);
        return Ok();
    }
}
