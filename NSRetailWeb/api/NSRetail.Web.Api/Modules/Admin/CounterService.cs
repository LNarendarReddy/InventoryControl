using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using NSRetail.Web.Api.Core;
using static NSRetail.Web.Api.Modules.Admin.AdminData;

namespace NSRetail.Web.Api.Modules.Admin;

/// <summary>Counter List of the Windows app, with its two forms: the counter, and the payment gateways of its payment modes.</summary>
public class CounterService(Database database, CloudDatabase cloud, LookupService lookups, EditableLists lists, CurrentUser user)
{
    public async Task<ReportRun> ListAsync(CancellationToken cancel) =>
        // The gateway settings hold passwords, so they stay on the server.
        lists.Show("Branch Counters", await database.ReadProcedureAsync("USP_R_BRANCHCOUNTER_LEGACY", null, null, cancel),
        [
            new("COUNTERNAME", "Name"), new("BRANCHNAME", "Branch"), new("ISMOBILECOUNTER", "Is Mobile Counter") { YesNo = true },
            new("PAYMENTGATEWAYINFONAME", "Payment Gateway"), new("CREATEDBY", "Created By"), new("CREATEDDATE", "Created Date"),
            new("UPDATEDBY", "Updated By", true), new("UPDATEDDATE", "Updated Date", true), new("COUNTERID", "COUNTERID"), new("BRANCHID", "BRANCHID")
        ]);

    /// <param name="id">0 for a new counter.</param>
    public async Task<CounterForm> FormAsync(int id)
    {
        await using var connection = database.Connect();
        var gateways = await GatewaysAsync(connection);
        var stored = id > 0 ? await FindAsync(connection, id) : null;
        string? type = gateways.Find(gateway => gateway.Id == stored?.GatewayId)?.Type;
        return new CounterForm(await BranchesAsync(), gateways.Where(IsOfCounter).ToList(), stored?.GatewayId,
            type is null ? null : GatewayConfig.Read(type, stored!.Config));
    }

    /// <param name="id">0 for a new counter.</param>
    public async Task<SavedEntry> SaveAsync(int id, CounterInput input)
    {
        string name = Text(input.Name, "Counter Name", 50);
        int branch = Picked(input.BranchId, "Branch");
        await using var connection = database.Connect();
        var stored = id > 0 ? await FindAsync(connection, id) : null;
        await connection.CheckExistsAsync("BRANCH", "BRANCHID", branch, "branch");
        await connection.CheckUniqueAsync("BRANCHCOUNTER", "COUNTERID", "COUNTERNAME", id, name, "counter");

        string? config = null;
        if (input.GatewayId is int gatewayId)
        {
            var gateway = (await GatewaysAsync(connection)).Find(entry => entry.Id == gatewayId && IsOfCounter(entry))
                ?? throw new UserException("Select a supported payment gateway or clear the selection.");
            string? present = stored?.GatewayId == gatewayId ? stored.Config : null;
            string? second = input.Second;
            if (GatewayConfig.HasPassword(gateway.Type) && string.IsNullOrEmpty(second)) second = GatewayConfig.Password(present);
            if (string.IsNullOrWhiteSpace(input.First) || string.IsNullOrWhiteSpace(second)) throw new UserException("Complete the payment gateway settings.");
            config = GatewayConfig.Write(gateway.Type, present, input.First, second);
        }
        int saved = await connection.SaveAsync("USP_CU_BRANCHCOUNTER", new
        {
            COUNTERID = id, COUNTERNAME = name, BRANCHID = branch, USERID = user.UserId,
            ISMOBILECOUNTER = input.IsMobile, // The procedure uses it only for a new counter.
            PaymentGatewayID = input.GatewayId, PaymentGatewayAdditionalConfig = config
        }, "counter");
        lookups.Clear();
        return new SavedEntry(saved);
    }

    public async Task DeleteAsync(int id)
    {
        await using var connection = database.Connect();
        await FindAsync(connection, id);
        await connection.SaveAsync("USP_D_BRANCHCOUNTER", new { COUNTERID = id, USERID = user.UserId }, "counter");
        lookups.Clear();
    }

    public async Task<CounterModes> ModesAsync(int id)
    {
        await using var connection = database.Connect();
        await FindAsync(connection, id);
        var gateways = await GatewaysAsync(connection);
        var modes = (await StoredModesAsync(connection, id)).Select(mode => new CounterMode(mode.Id, mode.Name, mode.Configurable, mode.Available, mode.GatewayId,
            GatewayConfig.Read(gateways.Find(gateway => gateway.Id == mode.GatewayId)?.Type, mode.Config))).ToList();
        return new CounterModes(await BranchesAsync(), gateways, modes);
    }

    public async Task SaveModesAsync(int id, CounterModesInput input)
    {
        string name = Text(input.Name, "Counter Name", 50);
        int branch = Picked(input.BranchId, "Branch");
        await using var connection = database.Connect();
        await FindAsync(connection, id);
        var gateways = await GatewaysAsync(connection);
        var stored = (await StoredModesAsync(connection, id)).ToDictionary(mode => mode.Id);
        var chosen = (input.Modes ?? []).DistinctBy(mode => mode.Id).Select(mode =>
        {
            var present = stored.GetValueOrDefault(mode.Id) ?? throw new UserException("This payment mode does not exist.", 404);
            var gateway = !present.Configurable ? null : gateways.Find(entry => entry.Id == mode.GatewayId)
                ?? throw new UserException($"Select an active payment gateway for {present.Name}.");
            return (Input: mode, Stored: present, Gateway: gateway);
        }).ToList();

        // All BharathPe modes of a counter share one sign-in. An empty password keeps the stored one.
        bool Shares((CounterModeInput Input, StoredMode Stored, Gateway? Gateway) mode) => mode.Gateway is not null && GatewayConfig.HasPassword(mode.Gateway.Type);
        string? password = chosen.Where(Shares).Select(mode => mode.Input.Second).FirstOrDefault(value => !string.IsNullOrEmpty(value))
            ?? stored.Values.Where(mode => mode.GatewayId is int gatewayId && gateways.Exists(gateway => gateway.Id == gatewayId && GatewayConfig.HasPassword(gateway.Type)))
                .Select(mode => GatewayConfig.Password(mode.Config)).FirstOrDefault(value => value is not null);

        var table = new DataTable();
        table.Columns.Add("MOPID", typeof(int));
        table.Columns.Add("PAYMENTGATEWAYINFOID", typeof(int));
        table.Columns.Add("PAYMENTGATEWAYADDITIONALCONFIG", typeof(string));
        foreach (var mode in chosen)
        {
            if (mode.Gateway is null) table.Rows.Add(mode.Input.Id, DBNull.Value, DBNull.Value);
            else table.Rows.Add(mode.Input.Id, mode.Gateway.Id, GatewayConfig.Write(mode.Gateway.Type, mode.Stored.GatewayId == mode.Gateway.Id ? mode.Stored.Config : null,
                mode.Input.First, Shares(mode) ? password : mode.Input.Second));
        }
        await connection.SaveAsync("USP_CU_BRANCHCOUNTER_MOPCONFIG", new
        {
            COUNTERID = id, COUNTERNAME = name, BRANCHID = branch, USERID = user.UserId, ISMOBILECOUNTER = input.IsMobile,
            Mappings = table.AsTableValuedParameter("dbo.BRANCHCOUNTERMOPTYPE")
        }, "counter");
        lookups.Clear();
    }

    /// <summary>Lets the counter be installed on another computer.</summary>
    public async Task ClearHddNumberAsync(int id, ClearHddInput input)
    {
        string reason = Text(input.Reason, "Reason", 500);
        await using (var connection = database.Connect()) await FindAsync(connection, id);
        await using var cloudConnection = await cloud.OpenAsync();
        await cloudConnection.ExecuteAsync("USP_CLR_HDDSNO", new { COUNTERID = id, USERID = user.UserId, Reason = reason }, commandType: CommandType.StoredProcedure);
    }

    private class StoredCounter
    {
        public int? GatewayId { get; init; }
        public string? Config { get; init; }
    }

    private class StoredMode
    {
        public int Id { get; init; }
        public string Name { get; init; } = "";
        public bool Configurable { get; init; }
        public bool Available { get; init; }
        public int? GatewayId { get; init; }
        public string? Config { get; init; }
    }

    // The counter form has offered only these two since the payment modes got their own gateways.
    private static bool IsOfCounter(Gateway gateway) => gateway.Type.ToLowerInvariant() is "pinelabs" or "bharathpe";

    private async Task<List<Entry>> BranchesAsync() =>
        (await lookups.BranchesAsync(null, includeDeleted: false)).Select(branch => new Entry(branch.Id, branch.Name)).ToList();

    private static async Task<List<Gateway>> GatewaysAsync(SqlConnection connection) => (await connection.QueryAsync<Gateway>("""
        SELECT PAYMENTGATEWAYINFOID AS Id, CAST(PAYMENTGATEWAYINFONAME AS nvarchar(200)) AS Name, CAST(ISNULL(PAYMENTGATEWAYINFOTYPE, '') AS nvarchar(100)) AS Type
        FROM dbo.PAYMENTGATEWAYINFO WHERE DELETEDDATE IS NULL
        """)).ToList();

    private static async Task<StoredCounter> FindAsync(SqlConnection connection, int id) => await connection.QuerySingleOrDefaultAsync<StoredCounter>("""
        SELECT PAYMENTGATEWAYID AS GatewayId, PAYMENTGATEWAYADDITIONALCONFIG AS Config FROM dbo.BRANCHCOUNTER WHERE COUNTERID = @id AND DELETEDDATE IS NULL
        """, new { id }) ?? throw new UserException("This counter does not exist.", 404);

    private static async Task<List<StoredMode>> StoredModesAsync(SqlConnection connection, int id) =>
        (await connection.QueryAsync("USP_R_BRANCHCOUNTERMOP", new { COUNTERID = id }, commandType: CommandType.StoredProcedure)).Select(row => new StoredMode
        {
            Id = (int)row.MOPID, Name = (string?)row.MOPNAME ?? "", Configurable = (bool)row.ISGATEWAYCONFIGURABLE, Available = (bool)row.ISAVAILABLE,
            GatewayId = (int?)row.PAYMENTGATEWAYINFOID, Config = (string?)row.PAYMENTGATEWAYADDITIONALCONFIG
        }).ToList();
}
