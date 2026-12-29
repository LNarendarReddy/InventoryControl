using Microsoft.AspNetCore.Mvc;
using NSRetail.Web.Api.Core;
using NSRetail.Web.Api.Modules.UserAccess;

namespace NSRetail.Web.Api.Controllers;

[Route("api/roles")]
[RequireModule("user-access", "User Access")]
[RequireAccess(UserAccessKeys.Roles)]
public class RolesController(UserService users, AccessListService accessLists) : SignedInController
{
    [HttpGet]
    public async Task<ActionResult<List<Role>>> GetRoles() => await users.RolesAsync();

    [HttpGet("{id:int}/access"), RequireAccess(UserAccessKeys.EditRoleAccess)]
    public async Task<ActionResult<AccessList>> GetAccess(int id) => await accessLists.ForRoleAsync(id);

    [HttpPut("{id:int}/access"), RequireAccess(UserAccessKeys.EditRoleAccess)]
    public async Task<IActionResult> SaveAccess(int id, AccessChange change)
    {
        await accessLists.SaveForRoleAsync(id, change);
        return Ok();
    }
}
