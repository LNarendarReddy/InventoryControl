using Microsoft.AspNetCore.Mvc;
using NSRetail.Web.Api.Core;
using NSRetail.Web.Api.Modules.UserAccess;

namespace NSRetail.Web.Api.Controllers;

/// <summary>Tells the User Access page which screens and buttons to show. Every request is checked again.</summary>
[Route("api/user-access")]
[RequireModule("user-access", "User Access")]
public class UserAccessController(CurrentUser user, AccessService access) : SignedInController
{
    [HttpGet]
    public async Task<ActionResult<UserAccessRights>> GetRights()
    {
        var keys = (await access.GetAsync(user.UserId))!;
        bool Has(string key) => AccessService.Has(keys, key);
        return new UserAccessRights(
            Has(UserAccessKeys.Users) ? new UserRights(Has(UserAccessKeys.CreateUser), Has(UserAccessKeys.UpdateUser),
                Has(UserAccessKeys.DeleteUser), Has(UserAccessKeys.EditUserAccess)) : null,
            Has(UserAccessKeys.Roles) ? new RoleRights(Has(UserAccessKeys.EditRoleAccess)) : null);
    }
}
