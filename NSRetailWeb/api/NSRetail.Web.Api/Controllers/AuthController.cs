using System.Data;
using System.Security.Claims;
using Dapper;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Controllers;

/// <summary>Sign-in and password. These work without the checks of SignedInController, so a one-time password can be changed.</summary>
[ApiController]
[Route("api/auth")]
public class AuthController(Database database, PasswordCipher cipher) : ControllerBase
{
    [HttpPost("login")]
    public async Task<ActionResult<LoginResult>> Login(LoginRequest request, [FromServices] AccessService access,
        [FromServices] LoginGuard guard, CancellationToken cancel)
    {
        string userName = request.UserName?.Trim().ToLowerInvariant() ?? "", password = request.Password?.Trim() ?? "";
        if (userName.Length == 0 || password.Length == 0) throw new UserException("Enter the user name and password.");

        guard.Start(HttpContext.Connection.RemoteIpAddress, userName);

        await using var connection = database.Connect();
        // USP_R_USERLOGIN compares this with the Windows version. The web app has its own version, so it passes the expected one.
        string? version = await connection.ExecuteScalarAsync<string>("SELECT CONFIGVALUE FROM CONFIG WHERE CONFIGNAME = 'APPVERSION'");
        var result = await database.ReadProcedureAsync("USP_R_USERLOGIN",
            new { USERNAME = userName, PASSWORD = cipher.Encrypt(password), APPVERSION = version }, null, cancel);

        if (result.Rows.Count == 0 || result.IndexOf("USERID") < 0)
            throw new UserException(result.Rows.FirstOrDefault()?[0] as string ?? "Error in login", 401);
        guard.Succeeded(HttpContext.Connection.RemoteIpAddress, userName);

        string Value(string column) => Convert.ToString(result.Rows[0][result.IndexOf(column)])?.Trim() ?? "";
        int userId = int.Parse(Value("USERID"));
        access.Forget(userId);
        await SignInCookie.WriteAsync(HttpContext,
        [
            new("uid", userId.ToString()), new("username", Value("USERNAME")), new("fullname", Value("FULLNAME")),
            new("role", Value("ROLENAME")), new("category", Value("CATEGORYID") is { Length: > 0 } category ? category : "0"),
            new("changepassword", Value("ISOTP") == "True" ? "1" : "0")
        ]);
        return new LoginResult(Value("ISOTP") == "True");
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return Ok();
    }

    [HttpPost("password"), Authorize]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, [FromServices] CurrentUser user)
    {
        string oldPassword = request.OldPassword?.Trim() ?? "", newPassword = request.NewPassword?.Trim() ?? "";
        if (newPassword.Length == 0) throw new UserException("Enter the new password.");

        await using var connection = database.Connect();
        string? stored = await connection.ExecuteScalarAsync<string>(
            "SELECT PASSWORDSTRING FROM TBLUSER WHERE USERID = @UserId AND DELETEDBY IS NULL", new { user.UserId });
        if (stored is null || stored != cipher.Encrypt(oldPassword)) throw new UserException("Invalid Old Password");

        await connection.ExecuteAsync("USP_U_PASSWORD", new { USERID = user.UserId, PASSWORDSTRING = cipher.Encrypt(newPassword) },
            commandType: CommandType.StoredProcedure);
        await SignInCookie.ReplaceAsync(HttpContext, "changepassword", "0");
        return Ok();
    }
}
