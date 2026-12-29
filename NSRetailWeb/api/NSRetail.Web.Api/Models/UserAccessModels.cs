namespace NSRetail.Web.Api.Models;

/// <summary>What the signed-in user may do in User Access. Users or Roles is null when the screen may not be opened.</summary>
public record UserAccessRights(UserRights? Users, RoleRights? Roles);
public record UserRights(bool Create, bool Update, bool Delete, bool EditAccess);
public record RoleRights(bool EditAccess);

public record Role(int Id, string Name);
/// <summary>The lists of the New and Edit User form.</summary>
public record UserFormLists(List<Role> Roles, List<Branch> Branches, List<Category> Categories, List<SubCategory> SubCategories, List<ReportingLead> Leads);
public record ReportingLead(int Id, string Name);

public record UserInput(string? UserName, string? FullName, string? Phone, string? Email, int? Gender, int? RoleId, int? ReportingLeadId,
    int? CategoryId, int? SubCategoryId, int? BranchId);
/// <param name="FirstPassword">Only for a new user, who must change it after the first sign-in.</param>
public record SavedUser(int Id, string? FirstPassword = null);
/// <summary>The one-time password with which the user signs in the first time.</summary>
public record PasswordReset(string Password);

/// <summary>A line of the access list. An action the line does not have is null, the others are the id to grant.</summary>
public record AccessItem(int Id, int? ParentId, string Title, int? View, int? Create, int? Update, int? Delete, int? Execute);
/// <param name="Granted">Ids of the actions the role or user has now.</param>
public record AccessList(List<AccessItem> Items, List<int> Granted);
/// <param name="ApplyToUsers">Only for a role: makes the same changes for all its users.</param>
public record AccessChange(int[]? Added, int[]? Removed, bool ApplyToUsers);
