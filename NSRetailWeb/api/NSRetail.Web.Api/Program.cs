using Microsoft.AspNetCore.Authentication.Cookies;
using NSRetail.Web.Api.Core;
using NSRetail.Web.Api.Modules.Dashboard;
using NSRetail.Web.Api.Modules.Reports;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true);

builder.Services.AddMemoryCache();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddResponseCompression();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<PasswordCipher>();
builder.Services.AddSingleton<Database>();
builder.Services.AddSingleton<AccessService>();
builder.Services.AddSingleton<LookupService>();
builder.Services.AddScoped<CurrentUser>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.Cookie.Name = "nsretail";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
    options.Events.OnRedirectToLogin = context => { context.Response.StatusCode = 401; return Task.CompletedTask; };
    options.Events.OnRedirectToAccessDenied = context => { context.Response.StatusCode = 403; return Task.CompletedTask; };
});
builder.Services.AddAuthorization();

// One entry per module. A new module adds its own folder under Modules and one line here.
IWebModule[] modules = [new DashboardModule(), new ReportsModule()];
foreach (var module in modules) module.AddServices(builder.Services);

var app = builder.Build();
app.Services.GetRequiredService<Database>();
app.Services.GetRequiredService<PasswordCipher>();

app.UseExceptionHandler();
app.UseResponseCompression();
app.Use(async (context, next) =>
{
    // Another site cannot add this header, so it cannot post on behalf of a signed-in user.
    if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method)
        && context.Request.Headers["X-NSRetail"] != "web")
    {
        context.Response.StatusCode = 400;
        return;
    }
    context.Response.Headers.CacheControl = "no-store";
    await next();
});
app.UseAuthentication();
app.UseAuthorization();

var api = app.MapGroup("/api");
api.MapAuth();
var signedIn = api.MapGroup("").RequireAuthorization().AddEndpointFilter<ActiveUserFilter>();
signedIn.MapAppInfo();
foreach (var module in modules) module.MapEndpoints(signedIn.MapGroup(module.RoutePrefix));

app.Run();