using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting.WindowsServices;
using NSRetail.Web.Api.Core;
using NSRetail.Web.Api.Modules.Admin;
using NSRetail.Web.Api.Modules.Dashboard;
using NSRetail.Web.Api.Modules.Reports;
using NSRetail.Web.Api.Modules.UserAccess;

// A Windows service starts in System32, so the files are looked up beside the program.
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args, ContentRootPath = WindowsServiceHelpers.IsWindowsService() ? AppContext.BaseDirectory : null
});
builder.Host.UseWindowsService(options => options.ServiceName = "NSRetailWeb");

// On the server the settings are outside the program folder, so an update does not touch them. See deploy\Install.ps1.
if (builder.Configuration["settings"] is { Length: > 0 } settingsFolder)
{
    builder.Configuration.AddJsonFile(Path.Combine(settingsFolder, "appsettings.Local.json"), optional: false);
    // Keeps users signed in when the service restarts.
    var keys = builder.Services.AddDataProtection().SetApplicationName("NSRetailWeb")
        .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(settingsFolder, "keys")));
    if (OperatingSystem.IsWindows())
    {
        keys.ProtectKeysWithDpapi(protectToLocalMachine: true);
        builder.Configuration.AddDecryptedValues();
    }
}
else builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true);

builder.Services.AddMemoryCache();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddResponseCompression();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<PasswordCipher>();
builder.Services.AddSingleton<LoginGuard>();
builder.Services.AddSingleton<Database>();
builder.Services.AddSingleton<CloudDatabase>();
builder.Services.AddSingleton<AccessService>();
builder.Services.AddSingleton<LookupService>();
builder.Services.AddSingleton<ModuleMenus>();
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

builder.Services.AddControllers(options => options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
    .ConfigureApiBehaviorOptions(options =>
    {
        // Every error has the same shape: { "message": "..." }.
        options.SuppressMapClientErrors = true;
        options.InvalidModelStateResponseFactory = _ => new BadRequestObjectResult(new ErrorResponse("The request is not valid."));
    });

// Dashboard
builder.Services.AddScoped<DashboardService>();

// Reports. Every class in Modules/Reports/Definitions is found by itself.
builder.Services.AddSingleton<ReportMenu>();
builder.Services.AddSingleton<ReportResults>();
builder.Services.AddScoped<ReportService>();
foreach (var type in typeof(Report).Assembly.GetTypes().Where(type => !type.IsAbstract && type.IsSubclassOf(typeof(Report))))
    builder.Services.AddSingleton(typeof(Report), type);

// User Access. Its list and those of Admin have their own store for Excel export, so they do not push out the results of reports.
builder.Services.AddKeyedSingleton<ReportResults>("users");
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<AccessListService>();

// Admin
builder.Services.AddScoped<EditableLists>();
builder.Services.AddScoped<BranchService>();
builder.Services.AddScoped<CounterService>();
builder.Services.AddScoped<DealerService>();
builder.Services.AddScoped<MasterService>();
builder.Services.AddScoped<SystemService>();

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
    var headers = context.Response.Headers;
    headers.CacheControl = "no-store";
    headers.XContentTypeOptions = "nosniff";
    headers["Referrer-Policy"] = "same-origin";
    headers.ContentSecurityPolicy = "default-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; font-src 'self' data:; "
        + "object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
    await next();
});

// The published package holds the web pages in wwwroot. During development Vite serves them.
bool servesPages = File.Exists(Path.Combine(app.Environment.ContentRootPath, "wwwroot", "index.html"));
// Files under assets have a new name in every version, so the browser may keep them. The page itself is checked each time.
var pageFiles = new StaticFileOptions
{
    OnPrepareResponse = file => file.Context.Response.Headers.CacheControl =
        file.Context.Request.Path.StartsWithSegments("/assets") ? "public, max-age=31536000, immutable" : "no-cache"
};
if (servesPages)
{
    app.UseDefaultFiles();
    app.UseStaticFiles(pageFiles);
}
app.UseRouting(); // After the files, because the page address below matches every path.
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapFallback("/api/{**path}", () => Results.NotFound());
if (servesPages)
{
    app.MapGet("/assets/{**path}", () => Results.NotFound());
    // Report addresses contain dots, so the usual pattern, which leaves out file names, does not fit.
    app.MapFallbackToFile("{**path}", "index.html", pageFiles);
}

app.Run();
