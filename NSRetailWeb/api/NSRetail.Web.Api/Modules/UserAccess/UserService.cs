using System.Data;
using Dapper;
using NSRetail.Web.Api.Core;
using NSRetail.Web.Api.Modules.Reports;

namespace NSRetail.Web.Api.Modules.UserAccess;

/// <summary>The User List and the User form of the Windows app. It always uses the main database, not an older financial year.</summary>
public class UserService(Database database, LookupService lookups, AccessService access, CurrentUser user, PasswordCipher cipher,
    [FromKeyedServices("users")] ReportResults results)
{
    // The same one-time password as in the Windows app. The user must change it at the first sign-in.
    private const string FirstPassword = "Password@1234";
    private const int MaxLength = 50; // Of the parameters of USP_CU_USER, which cuts longer values.

    /// <summary>Titles of the columns, in the order of the Windows app. The last ones are hidden until chosen under Columns.</summary>
    private static readonly (string Name, string Title, bool Hidden)[] Columns =
    [
        ("USERNAME", "User Name", false), ("FULLNAME", "Full Name", false), ("CNUMBER", "Mobile", false), ("ROLENAME", "Role", false),
        ("CATEGORYNAME", "Category", false), ("SUBCATEGORYNAME", "Sub Category", false), ("BRANCHNAME", "Branch", false), ("EMAIL", "Email", false),
        ("USERSTATUS", "Status", false), ("WHLOGINDATE", "WH Last Login", false), ("LITELOGINDATE", "Mobile Last Login", false),
        ("POSLOGINDATE", "POS Last Login", false), ("REPORTINGLEAD", "Reporting Lead", true), ("CREATEDBY", "Created By", true),
        ("CREATEDDATE", "Created Date", true), ("UPDATEDBY", "Updated By", true), ("UPDATEDDATE", "Updated Date", true), ("GENDER", "Gender", true),
        ("USERID", "USERID", true), ("ROLEID", "ROLEID", true), ("REPORTINGLEADID", "REPORTINGLEADID", true), ("CATEGORYID", "CATEGORYID", true),
        ("SUBCATEGORYID", "SUBCATEGORYID", true), ("BRANCHID", "BRANCHID", true)
    ];

    public async Task<ReportRun> ListAsync(string? status, CancellationToken cancel)
    {
        var all = await database.ReadProcedureAsync("USP_R_USER", null, null, cancel);
        // Only the listed columns, so the stored password never leaves the server.
        int[] source = Columns.Select(column => all.IndexOf(column.Name)).ToArray();
        int statusColumn = all.IndexOf("USERSTATUS"), gender = Array.FindIndex(Columns, column => column.Name == "GENDER");
        string? only = status switch { "all" => null, "inactive" => "IN-ACTIVE", _ => "ACTIVE" };
        var rows = all.Rows.Where(row => only is null || (string?)row[statusColumn] == only)
            .Select(row => Array.ConvertAll(source, index => row[index])).ToList();
        var types = source.Select(index => all.Columns[index].Type).ToArray();
        types[gender] = typeof(string);
        foreach (var row in rows) row[gender] = row[gender] switch { 0 => "Male", 1 => "Female", 2 => "Other", _ => null };

        var columns = Columns.Select((column, index) => new ReportColumn(column.Name, column.Title, ReportColumns.TypeName(types[index]), false, column.Hidden)).ToList();
        var table = new ResultTable(Columns.Select((column, index) => new DataColumnInfo(column.Name, types[index])).ToList(), rows);
        return new ReportRun(results.Add(user.UserId, "Users", columns, table, null), null, columns, rows);
    }

    public Stream Excel(string resultId, ExportRequest request) => ReportExcel.Create(results.Find(resultId, user.UserId)
        ?? throw new UserException("This list is no longer held on the server. Refresh it, then export.", 410), request.Columns, request.Rows);

    public async Task<UserFormLists> FormListsAsync()
    {
        await using var connection = database.Connect();
        var leads = await connection.QueryAsync<ReportingLead>(
            "SELECT USERID AS Id, USERNAME + ' - ' + FULLNAME AS Name FROM TBLUSER WHERE DELETEDDATE IS NULL ORDER BY USERNAME");
        return new UserFormLists(await RolesAsync(), await lookups.BranchesAsync(null, includeDeleted: false),
            await lookups.CategoriesAsync(null), await lookups.SubCategoriesAsync(null), leads.ToList());
    }

    public async Task<List<Role>> RolesAsync()
    {
        await using var connection = database.Connect();
        return (await connection.QueryAsync("USP_R_ROLE", commandType: CommandType.StoredProcedure))
            .Select(row => new Role((int)row.ROLEID, (string)row.ROLENAME)).ToList();
    }

    public async Task<SavedUser> CreateAsync(UserInput input) => new(await SaveAsync(null, input), FirstPassword);

    public async Task<SavedUser> UpdateAsync(int id, UserInput input) => new(await SaveAsync(await FindAsync(id), input));

    public async Task DeleteAsync(int id)
    {
        var found = await FindAsync(id);
        if (id == user.UserId) throw new UserException("You cannot delete your own user.");
        if (found.Deleted) throw new UserException("This user is already in-active.");
        await using var connection = database.Connect();
        await connection.ExecuteAsync("USP_D_USER", new { USERID = id, CUSERID = user.UserId }, commandType: CommandType.StoredProcedure);
        access.Forget(id);
    }

    public async Task<PasswordReset> ResetPasswordAsync(int id)
    {
        if ((await FindAsync(id)).Deleted) throw new UserException("This user is in-active.");
        await using var connection = database.Connect();
        await connection.ExecuteAsync("USP_U_CHANGEPASSWORD", new { UserID = id, PasswordString = cipher.Encrypt(FirstPassword) },
            commandType: CommandType.StoredProcedure);
        return new PasswordReset(FirstPassword);
    }

    /// <summary>A user of the User List, or an error when there is none with this id.</summary>
    public async Task<StoredUser> FindAsync(int id)
    {
        await using var connection = database.Connect();
        return await connection.QuerySingleOrDefaultAsync<StoredUser>("""
            SELECT U.USERID AS Id, U.USERNAME AS UserName, U.ROLEID AS RoleId, U.REPORTINGLEADID AS LeadId, U.CATEGORYID AS CategoryId,
                U.SUBCATEGORYID AS SubCategoryId, U.BRANCHID AS BranchId, CAST(CASE WHEN U.DELETEDDATE IS NULL THEN 0 ELSE 1 END AS BIT) AS Deleted
            FROM TBLUSER U INNER JOIN TBLROLE R ON R.ROLEID = U.ROLEID
            WHERE U.USERID = @id AND R.ROLENAME <> 'Discount Admin'
            """, new { id }) ?? throw new UserException("This user does not exist.", 404);
    }

    public class StoredUser
    {
        public int Id { get; init; }
        public string UserName { get; init; } = "";
        public int RoleId { get; init; }
        public int? LeadId { get; init; }
        public int? CategoryId { get; init; }
        public int? SubCategoryId { get; init; }
        public int? BranchId { get; init; }
        public bool Deleted { get; init; }
    }

    private async Task<int> SaveAsync(StoredUser? stored, UserInput input)
    {
        string userName = Text(input.UserName, "User Name"), fullName = Text(input.FullName, "Full Name"),
            phone = Text(input.Phone, "Phone Number"), email = Text(input.Email, "Email");
        if (input.Gender is not (0 or 1 or 2)) throw new UserException("Please select Gender.");

        var lists = await FormListsAsync();
        // An entry that is no longer in a list stays valid for a user who already has it.
        int role = Pick(input.RoleId, stored?.RoleId, lists.Roles.Select(entry => entry.Id), "Role");
        int lead = Pick(input.ReportingLeadId, stored?.LeadId, lists.Leads.Select(entry => entry.Id), "Reporting Lead");
        int category = Pick(input.CategoryId, stored?.CategoryId, lists.Categories.Select(entry => entry.Id), "Category");
        int branch = Pick(input.BranchId, stored?.BranchId, lists.Branches.Select(entry => entry.Id), "Branch");
        int subCategory = input.SubCategoryId ?? 0; // The Windows app also stores 0 when there is none.
        if (subCategory != 0 && !(subCategory == stored?.SubCategoryId && category == stored.CategoryId)
            && !lists.SubCategories.Any(entry => entry.Id == subCategory && entry.CategoryId == category))
            throw new UserException("The Sub Category does not belong to the Category.");

        await using var connection = database.Connect();
        // USP_CU_USER checks this only for a new user.
        if (stored is not null && !string.Equals(stored.UserName, userName, StringComparison.OrdinalIgnoreCase)
            && await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM TBLUSER WHERE USERNAME = @userName AND USERID <> @Id AND DELETEDDATE IS NULL",
                new { userName, stored.Id }) > 0)
            throw new UserException("Username has to be unique");

        int id = await connection.ExecuteScalarAsync<int>("USP_CU_USER", new
        {
            USERID = stored?.Id ?? 0, ROLEID = role, REPORTINGLEADID = lead, CATEGORYID = category, BRANCHID = branch, USERNAME = userName,
            PASSWORDSTRING = cipher.Encrypt(FirstPassword), // Used only for a new user.
            FULLNAME = fullName, EMAIL = email, CNUMBER = phone, GENDER = input.Gender, CUSERID = user.UserId, SUBCATEGORYID = subCategory
        }, commandType: CommandType.StoredProcedure);
        access.Forget(id); // A new role brings its own access.
        return id;

        static string Text(string? value, string label)
        {
            string text = value?.Trim() ?? "";
            if (text.Length == 0) throw new UserException($"Please enter {label}.");
            return text.Length <= MaxLength ? text : throw new UserException($"{label} can have at most {MaxLength} characters.");
        }

        static int Pick(int? value, int? current, IEnumerable<int> allowed, string label) =>
            value is int chosen && (chosen == current || allowed.Contains(chosen)) ? chosen : throw new UserException($"Please select {label}.");
    }
}
