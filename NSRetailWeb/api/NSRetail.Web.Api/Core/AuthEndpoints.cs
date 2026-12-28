using System.Data;
using System.Security.Claims;
using Dapper;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace NSRetail.Web.Api.Core;

public record LoginRequest(string? UserName, string? Password);
public record ChangePasswordRequest(string? OldPassword, string? NewPassword);

public static class AuthEndpoints
{
    public static void MapAuth(this RouteGroupBuilder api)
    {
        api.MapPost("/auth/login", LoginAsync);
        api.MapPost("/auth/logout", (HttpContext context) => context.SignOutAsync());
        api.MapPost("/auth/password", ChangePasswordAsync).RequireAuthorization();
    }

    private static async Task<IResult> LoginAsync(LoginRequest request, HttpContext context, Database database,
        PasswordCipher cipher, AccessService access, LoginGuard guard, CancellationToken cancel)
    {
        string userName = request.UserName?.Trim().ToLowerInvariant() ?? "", password = request.Password?.Trim() ?? "";
        if (userName.Length == 0 || password.Length == 0) throw new UserException("Enter the user name and password.");

        guard.Start(context.Connection.RemoteIpAddress, userName);

        await using var connection = database.Connect();
        // USP_R_USERLOGIN compares this with the Windows version. The web app has its own version, so it passes the expected one.
        string? version = await connection.ExecuteScalarAsync<string>("SELECT CONFIGVALUE FROM CONFIG WHERE CONFIGNAME = 'APPVERSION'");
        var result = await database.ReadProcedureAsync("USP_R_USERLOGIN",
            new { USERNAME = userName, PASSWORD = cipher.Encrypt(password), APPVERSION = version }, null, cancel);

        if (result.Rows.Count == 0 || result.IndexOf("USERID") < 0)
            throw new UserException(result.Rows.FirstOrDefault()?[0] as string ?? "Error in login", 401);
        guard.Succeeded(context.Connection.RemoteIpAddress, userName);

        string Value(string column) => Convert.ToString(result.Rows[0][result.IndexOf(column)])?.Trim() ?? "";
        int userId = int.Parse(Value("USERID"));
        access.Forget(userId);
        await SignInAsync(context,
        [
            new("uid", userId.ToString()), new("username", Value("USERNAME")), new("fullname", Value("FULLNAME")),
            new("role", Value("ROLENAME")), new("category", Value("CATEGORYID") is { Length: > 0 } category ? category : "0"),
            new("changepassword", Value("ISOTP") == "True" ? "1" : "0")
        ]);
        return Results.Ok(new { mustChangePassword = Value("ISOTP") == "True" });
    }

    private static async Task<IResult> ChangePasswordAsync(ChangePasswordRequest request, HttpContext context,
        CurrentUser user, Database database, PasswordCipher cipher)
    {
        string oldPassword = request.OldPassword?.Trim() ?? "", newPassword = request.NewPassword?.Trim() ?? "";
        if (newPassword.Length == 0) throw new UserException("Enter the new password.");

        await using var connection = database.Connect();
        string? stored = await connection.ExecuteScalarAsync<string>(
            "SELECT PASSWORDSTRING FROM TBLUSER WHERE USERID = @UserId AND DELETEDBY IS NULL", new { user.UserId });
        if (stored is null || stored != cipher.Encrypt(oldPassword)) throw new UserException("Invalid Old Password");

        await connection.ExecuteAsync("USP_U_PASSWORD", new { USERID = user.UserId, PASSWORDSTRING = cipher.Encrypt(newPassword) },
            commandType: CommandType.StoredProcedure);
        await ReplaceClaimAsync(context, "changepassword", "0");
        return Results.Ok();
    }

    public static Task ReplaceClaimAsync(HttpContext context, string type, string? value)
    {
        var claims = context.User.Claims.Where(claim => claim.Type != type).ToList();
        if (value is not null) claims.Add(new Claim(type, value));
        return SignInAsync(context, claims);
    }

    private static Task SignInAsync(HttpContext context, IEnumerable<Claim> claims) => context.SignInAsync(
        new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
}