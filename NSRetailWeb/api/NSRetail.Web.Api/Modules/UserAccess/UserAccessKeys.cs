namespace NSRetail.Web.Api.Modules.UserAccess;

/// <summary>The access keys of the buttons, as in the Windows app.</summary>
public static class UserAccessKeys
{
    private const string User = "6CF2EAD9-ECC8-4566-8680-D23CAB3BF4EC", Role = "D1366B69-A667-4502-AB56-D6206ABE8B0E";
    public const string Users = User + "::View", CreateUser = User + "::Create", UpdateUser = User + "::Update", DeleteUser = User + "::Delete",
        EditUserAccess = "FBB23188-968A-4E8B-A615-A6ED34C2A2A6::Execute",
        Roles = Role + "::View", EditRoleAccess = "9634C946-764F-4B4C-99A3-897D0346E5BF::Execute";
}
