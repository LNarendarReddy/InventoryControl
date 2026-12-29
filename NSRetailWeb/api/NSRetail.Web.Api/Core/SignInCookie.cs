using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace NSRetail.Web.Api.Core;

/// <summary>Writes what CurrentUser reads.</summary>
public static class SignInCookie
{
    public static Task WriteAsync(HttpContext context, IEnumerable<Claim> claims) => context.SignInAsync(
        new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));

    public static Task ReplaceAsync(HttpContext context, string type, string? value)
    {
        var claims = context.User.Claims.Where(claim => claim.Type != type).ToList();
        if (value is not null) claims.Add(new Claim(type, value));
        return WriteAsync(context, claims);
    }
}
