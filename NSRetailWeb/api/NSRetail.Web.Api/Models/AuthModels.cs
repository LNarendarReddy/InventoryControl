namespace NSRetail.Web.Api.Models;

public record LoginRequest(string? UserName, string? Password);
public record LoginResult(bool MustChangePassword);
public record ChangePasswordRequest(string? OldPassword, string? NewPassword);
