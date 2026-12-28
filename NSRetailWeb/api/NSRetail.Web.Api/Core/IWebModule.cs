namespace NSRetail.Web.Api.Core;

/// <summary>A part of the application, such as Reports. Each module owns its folder under Modules.</summary>
public interface IWebModule
{
    string RoutePrefix { get; }
    void AddServices(IServiceCollection services);
    void MapEndpoints(RouteGroupBuilder group);
}

public static class ModuleAccess
{
    /// <summary>Refuses every request of a module when the user may not open it.</summary>
    public static void RequireModule(this RouteGroupBuilder group, string moduleId, string title) =>
        group.AddEndpointFilter(async (context, next) =>
        {
            var services = context.HttpContext.RequestServices;
            var access = await services.GetRequiredService<AccessService>().GetAsync(services.GetRequiredService<CurrentUser>().UserId);
            return AppInfoEndpoints.CanOpen(moduleId, access!) ? await next(context)
                : throw new UserException($"You do not have access to {title}.", 403);
        });
}