using System.Security.Claims;
using Dapper;
using Microsoft.Extensions.Caching.Memory;

namespace NSRetail.Web.Api.Core;

public class CurrentUser(IHttpContextAccessor accessor)
{
    private ClaimsPrincipal Principal => accessor.HttpContext!.User;

    public int UserId => int.Parse(Get("uid")!);
    public int CategoryId => int.Parse(Get("category")!);
    public string UserName => Get("username")!;
    public string FullName => Get("fullname")!;
    public string Role => Get("role")!;
    public bool MustChangePassword => Get("changepassword") == "1";
    /// <summary>The selected older financial year, or null for the current one.</summary>
    public string? Database => Get("database");

    private string? Get(string type) => Principal.FindFirstValue(type);
}

/// <summary>Reads the same access list as AccessUtility in the Windows app.</summary>
public class AccessService(Database database, IMemoryCache cache)
{
    private static string Key(int userId) => $"access:{userId}";

    /// <returns>The user's access keys, or null when the user no longer exists.</returns>
    public Task<HashSet<string>?> GetAsync(int userId) => cache.GetOrCreateAsync(Key(userId), async entry =>
    {
        entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
        await using var connection = database.Connect();
        if (await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM TBLUSER WHERE USERID = @userId AND DELETEDBY IS NULL", new { userId }) == 0)
            return null;
        var keys = await connection.QueryAsync<string>("USP_R_USERACCESSINFO", new { UserID = userId },
            commandType: System.Data.CommandType.StoredProcedure);
        return keys.ToHashSet(StringComparer.OrdinalIgnoreCase);
    });

    public void Forget(int userId) => cache.Remove(Key(userId));

    /// <summary>An empty key means everyone may see it. A key without an action means View.</summary>
    public static bool Has(HashSet<string> access, string? key) =>
        string.IsNullOrEmpty(key) || access.Contains(key.Contains("::") ? key : $"{key}::View");
}

/// <summary>Stops deleted users, and users who must first change a one-time password.</summary>
public class ActiveUserFilter(CurrentUser user, AccessService access) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        if (await access.GetAsync(user.UserId) is null) return Results.Unauthorized();
        if (user.MustChangePassword) throw new UserException("Change your password first.", 403);
        return await next(context);
    }
}