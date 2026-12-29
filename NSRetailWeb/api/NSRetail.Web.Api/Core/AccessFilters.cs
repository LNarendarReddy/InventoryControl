using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace NSRetail.Web.Api.Core;

/// <summary>Stops deleted users, and users who must first change a one-time password.</summary>
[AttributeUsage(AttributeTargets.Class)]
public class ActiveUserAttribute : Attribute, IAsyncAuthorizationFilter, IOrderedFilter
{
    public int Order => 0;

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var services = context.HttpContext.RequestServices;
        var user = services.GetRequiredService<CurrentUser>();
        if (await services.GetRequiredService<AccessService>().GetAsync(user.UserId) is null) context.Result = new UnauthorizedResult();
        else if (user.MustChangePassword) throw new UserException("Change your password first.", 403);
    }
}

/// <summary>Refuses every request of a controller when the user may not open its module. It runs after ActiveUser.</summary>
[AttributeUsage(AttributeTargets.Class)]
public class RequireModuleAttribute(string moduleId, string title) : Attribute, IAsyncAuthorizationFilter, IOrderedFilter
{
    public int Order => 1;

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var services = context.HttpContext.RequestServices;
        var access = await services.GetRequiredService<AccessService>().GetAsync(services.GetRequiredService<CurrentUser>().UserId);
        if (!ModuleAccess.CanOpen(moduleId, access!)) throw new UserException($"You do not have access to {title}.", 403);
    }
}

/// <summary>Refuses a request when the user does not have this access key, such as the one of a button. It runs after RequireModule.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public class RequireAccessAttribute(string accessKey) : Attribute, IAsyncAuthorizationFilter, IOrderedFilter
{
    public int Order => 2;

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var services = context.HttpContext.RequestServices;
        var access = await services.GetRequiredService<AccessService>().GetAsync(services.GetRequiredService<CurrentUser>().UserId);
        if (!AccessService.Has(access!, accessKey)) throw new UserException("You do not have access to do this.", 403);
    }
}
