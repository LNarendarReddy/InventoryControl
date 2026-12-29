namespace NSRetail.Web.Api.Models;

public record SelectYearRequest(string Database);
public record FinancialYear(string Database, string Title);
public record SessionUser(string UserName, string FullName, string Role);
/// <summary>A tab of the header.</summary>
public record AppModule(string Id, string Title);
/// <summary>What the fixed header and status bar show on every page.</summary>
public record Session(SessionUser User, string Database, List<FinancialYear> Years, List<AppModule> Modules);
/// <summary>What the browser gets when a request is refused or fails.</summary>
public record ErrorResponse(string Message);
