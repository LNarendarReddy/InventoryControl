using Dapper;

namespace NSRetail.Web.Api.Core;

public record SelectYearRequest(string Database);

/// <summary>What the fixed header and status bar show on every page.</summary>
public static class AppInfoEndpoints
{
    private const string Reports = "8960ACB4-1BBD-4088-BB68-3CF95169EE13", StockReports = "ECF39692-2069-49EE-B629-5180248B7A94",
        TransactionReports = "24EFE702-B7A6-4723-83C6-509B50D3031E", Purchases = "47074E29-6645-49B1-894D-C7F3D17912AA",
        StoreStockInward = "E7913EE7-7518-47EC-97E2-AF5F51303901", Sales = "209ADE22-1126-4169-8733-4EF32533EC41";

    /// <summary>
    /// The dashboard, then the ribbon tabs of the Windows app, with the access keys each one needs. The first one a user may
    /// see opens after sign-in. The dashboard shows the figures of three reports, so it needs access to all three.
    /// </summary>
    private static readonly (string Id, string Title, string[] AccessKeys)[] Modules =
    [
        ("dashboard", "Dashboard", [Reports, StockReports, TransactionReports, Purchases, StoreStockInward, Sales]),
        ("operations", "Operations", ["7EEB4023-F8C7-4623-8452-F56FB5038365"]),
        ("reports", "Reports", [Reports]),
        ("offers", "Offer & Deals", ["3F1B304F-FA66-4310-809C-E58846E94782"]),
        ("admin", "Admin", ["7E9267A7-4A6A-44A5-9CEA-54DB75A9E8E8"]),
        ("user-access", "User Access", ["16D60C92-F709-4A43-AF51-3CC7EA1E12A1"]),
        ("item-extras", "Item Extras", ["16C97066-8CF4-4307-AE4F-A97B1255028F"])
    ];

    public static bool CanOpen(string moduleId, HashSet<string> access) =>
        Modules.First(module => module.Id == moduleId).AccessKeys.All(key => AccessService.Has(access, key));

    public static void MapAppInfo(this RouteGroupBuilder api)
    {
        api.MapGet("/app/session", async (CurrentUser user, AccessService access, Database database) =>
        {
            var keys = (await access.GetAsync(user.UserId))!;
            return new
            {
                user = new { user.UserName, user.FullName, user.Role },
                database = user.Database ?? database.MainDatabase,
                years = await ReadYearsAsync(database),
                modules = Modules.Where(module => CanOpen(module.Id, keys)).Select(module => new { module.Id, module.Title })
            };
        });

        api.MapPost("/app/refresh", (CurrentUser user, AccessService access, LookupService lookups) =>
        {
            access.Forget(user.UserId);
            lookups.Clear();
            return Results.Ok();
        });

        api.MapPost("/app/year", async (SelectYearRequest request, HttpContext context, Database database) =>
        {
            if (!(await ReadYearsAsync(database)).Any(year => year.Database == request.Database))
                throw new UserException("That financial year is not available on this server.");
            await AuthEndpoints.ReplaceClaimAsync(context, "database", request.Database == database.MainDatabase ? null : request.Database);
            return Results.Ok();
        });
    }

    private record FinancialYear(string Database, string Title);

    private static async Task<List<FinancialYear>> ReadYearsAsync(Database database)
    {
        await using var connection = database.Connect();
        return (await connection.QueryAsync<FinancialYear>(
            "SELECT DATABASENAME AS [Database], DISPLAYNAME AS Title FROM CONNECTIONINFO WHERE HAS_DBACCESS(DATABASENAME) = 1 ORDER BY DISPLAYORDER")).ToList();
    }
}