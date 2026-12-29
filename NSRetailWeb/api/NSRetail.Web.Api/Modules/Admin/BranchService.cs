using System.Data;
using Dapper;
using NSRetail.Web.Api.Core;
using static NSRetail.Web.Api.Modules.Admin.AdminData;

namespace NSRetail.Web.Api.Modules.Admin;

/// <summary>Branch List and Branch of the Windows app. Admin always uses the main database, not an older financial year.</summary>
public class BranchService(Database database, CloudDatabase cloud, LookupService lookups, EditableLists lists, CurrentUser user)
{
    public async Task<ReportRun> ListAsync(CancellationToken cancel)
    {
        await using var connection = database.Connect();
        var states = (await connection.StatesAsync()).ToDictionary(state => state.Id, state => state.Name);
        return lists.Show("Branches", await database.ReadProcedureAsync("USP_R_BRANCH", null, null, cancel),
        [
            new("BRANCHNAME", "Name"), new("BRANCHCODE", "Code"), new("ISWAREHOUSE", "Is Warehouse") { YesNo = true }, new("ADDRESS", "Address"),
            new("STATENAME", "State") { Source = "STATEID", Names = states }, new("PHONENO", "Mobile"), new("LANDLINE", "Land Line"), new("EMAILID", "Email"),
            new("SUPERVISOR", "Supervisor"), new("SUPERVISORMOBILE", "Supervisor Mobile"), new("GRADE", "Grade"), new("BRANCHZONE", "Zone"),
            new("ENABLEDRAFTBILLS", "Draft Bills Enabled") { YesNo = true }, new("MRPFilterEnabled", "MRP Filter Enabled") { YesNo = true },
            new("StockCountingEnabled", "Stock Counting Enabled") { YesNo = true }, new("StockDispatchEnabled", "Stock Dispatch Enabled") { YesNo = true },
            .. ListColumn.Audit("UPDATEDATE"), new("BRANCHID", "BRANCHID"), new("STATEID", "STATEID"), new("SUPERVISORID", "SUPERVISORID"), new("BRANCHGRADEID", "BRANCHGRADEID")
        ]);
    }

    public async Task<BranchFormLists> FormListsAsync()
    {
        await using var connection = database.Connect();
        return new BranchFormLists(await connection.StatesAsync(),
            await connection.EntriesAsync("SELECT USERID AS Id, USERNAME + ' - ' + FULLNAME AS Name FROM dbo.TBLUSER WHERE DELETEDDATE IS NULL ORDER BY USERNAME"),
            await connection.EntriesAsync("SELECT BRANCHGRADEID AS Id, CAST(GRADE AS varchar(200)) AS Name FROM dbo.BRANCHGRADE WHERE DELETEDDATE IS NULL ORDER BY GRADE"));
    }

    /// <param name="id">0 for a new branch.</param>
    public async Task<SavedEntry> SaveAsync(int id, BranchInput input)
    {
        string code = Text(input.Code, "Branch code", 5), name = Text(input.Name, "Branch Name", 100), address = Text(input.Address, "Address", 500),
            phone = Text(input.Phone, "Phone No", 20), landline = Text(input.Landline, "Land Line", 20), email = Text(input.Email, "Email ID", 50);
        int state = Picked(input.StateId, "State"), supervisor = Picked(input.SupervisorId, "Supervisor");
        string? zone = OptionalText(input.Zone, "Zone", 50);

        await using var connection = database.Connect();
        bool isWarehouse = input.IsWarehouse;
        if (id > 0) // As in the Windows app, this cannot be changed later.
        {
            await connection.CheckExistsAsync("BRANCH", "BRANCHID", id, "branch");
            isWarehouse = await connection.ExecuteScalarAsync<bool>("SELECT ISNULL(ISWAREHOUSE, 0) FROM dbo.BRANCH WHERE BRANCHID = @id", new { id });
        }
        await connection.CheckExistsAsync("TBLSTATE", "STATEID", state, "state", "1 = 1");
        await connection.CheckExistsAsync("TBLUSER", "USERID", supervisor, "supervisor", "1 = 1");
        if (input.GradeId is int grade) await connection.CheckExistsAsync("BRANCHGRADE", "BRANCHGRADEID", grade, "grade", "1 = 1");
        await connection.CheckUniqueAsync("BRANCH", "BRANCHID", "BRANCHNAME", id, name, "branch name");

        int saved = await connection.SaveAsync("USP_CU_BRANCH", new
        {
            BRANCHID = id, BRANCHNAME = name, BRANCHCODE = code, ADDRESS = address, STATEID = state, PHONENO = phone, LANDLINE = landline, EMAILID = email,
            USERID = user.UserId, ISWAREHOUSE = isWarehouse, EnableDraftBills = input.EnableDraftBills ? 1 : 0, SUPERVISORID = supervisor,
            BRANCHGRADEID = input.GradeId, BRANCHZONE = zone
        }, "branch");
        lookups.Clear();
        return new SavedEntry(saved);
    }

    public async Task DeleteAsync(int id)
    {
        await using var connection = database.Connect();
        await connection.CheckExistsAsync("BRANCH", "BRANCHID", id, "branch");
        await connection.SaveAsync("USP_D_BRANCH", new { BRANCHID = id, USERID = user.UserId }, "branch");
        lookups.Clear();
    }

    /// <summary>Archives the accepted counting sheets and opens the branch for a new stock counting, also in the cloud.</summary>
    public async Task StartStockCountingAsync(int id)
    {
        // Opened first, so nothing changes in the warehouse when the cloud cannot be reached.
        await using var cloudConnection = await cloud.OpenAsync();
        await using var connection = database.Connect();
        await connection.CheckExistsAsync("BRANCH", "BRANCHID", id, "branch");
        await connection.SaveAsync("USP_U_INITIATESTOCKCOUNTING", new { BRANCHID = id, USERID = user.UserId }, "stock counting");
        await cloudConnection.ExecuteAsync("USP_U_INITIATESTOCKCOUNTING", new { BRANCHID = id, InitiateCounting = true }, commandType: CommandType.StoredProcedure);
    }

    public async Task SetStockDispatchAsync(int id, bool enabled)
    {
        await using var connection = database.Connect();
        await connection.CheckExistsAsync("BRANCH", "BRANCHID", id, "branch");
        await connection.SaveAsync("USP_U_STOCKDISPATCHSTATUS", new { BRANCHID = id, StockDispatchStatus = enabled, USERID = user.UserId }, "stock dispatch status");
    }
}
