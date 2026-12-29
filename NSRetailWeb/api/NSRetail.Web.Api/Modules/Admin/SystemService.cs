using System.Data;
using System.Text;
using Dapper;
using NSRetail.Web.Api.Core;
using static NSRetail.Web.Api.Modules.Admin.AdminData;

namespace NSRetail.Web.Api.Modules.Admin;

/// <summary>POS Release Management, Sync Status, Clear test sales and Clear Procedure Cache of the Windows app.</summary>
public class SystemService(Database database, CloudDatabase cloud, EditableLists lists, CurrentUser user, ILogger<SystemService> logger)
{
    private const int MainWarehouse = 45; // USP_D_SYNCSTATUS leaves this one alone, without saying so.
    private static readonly SemaphoreSlim TestSales = new(1, 1);

    public async Task<PosReleases> PosReleasesAsync(CancellationToken cancel)
    {
        await using var connection = await cloud.OpenAsync();
        var sets = await Database.ReadSetsAsync(connection, "USP_R_POS_RELEASEMANAGEMENT", null, cancel);
        var latest = sets[0].Rows.FirstOrDefault();
        return new PosReleases((string?)latest?[sets[0].IndexOf("AppVersion")], (string?)latest?[sets[0].IndexOf("DBVersion")], lists.Show("POS Releases", sets[1],
        [
            new("BRANCHNAME", "Branch"), new("BRANCHCODE", "Branch Code"), new("COUNTERNAME", "Counter Name"), new("COUNTERTYPE", "Counter Type"),
            new("INSTALLEDAPPVERSION", "Installed App Version"), new("INSTALLEDDBVERSION", "Installed DB Version"), new("TARGETAPPVERSION", "Target App Version"),
            new("TARGETDBVERSION", "Target DB Version"), new("BUILDRELEASEDATE", "Build Release Time"), new("LASTVERSIONCHECK", "Last Version Check"),
            new("LATESTINSTALLEDMATCH", "Latest = Installed?"), new("LATESTTARGETMATCH", "Latest = Target?"),
            new("INSTALLEDTARGETMATCH", "Installed = Target?", true), new("COUNTERID", "COUNTERID")
        ]));
    }

    /// <summary>Makes the latest version the target of these counters. They install it by themselves.</summary>
    public async Task<ReleasedCounters> ReleasePosAsync(PosReleaseInput input)
    {
        int[] ids = (input.CounterIds ?? []).Distinct().ToArray();
        if (ids.Length == 0) throw new UserException("Please select at least one counter.");
        var table = new DataTable();
        table.Columns.Add("COUNTERID", typeof(int));
        foreach (int id in ids) table.Rows.Add(id);
        await using var connection = await cloud.OpenAsync();
        int count = await connection.SaveAsync("USP_U_POS_RELEASEBUILD",
            new { CounterIDs = table.AsTableValuedParameter("dbo.BRANCHCOUNTERIDTYPE"), USERID = user.UserId }, "release");
        return new ReleasedCounters(count);
    }

    public async Task<ReportRun> SyncStatusAsync(CancellationToken cancel)
    {
        await using var connection = await cloud.OpenAsync();
        var sets = await Database.ReadSetsAsync(connection, "USP_R_SHOWSYNC", null, cancel);
        return lists.Show("Sync Status", sets[0],
        [
            new("LOCATIONNAME", "Location"), new("ENTITYNAME", "Entity"), new("SYNCDIRECTION", "Sync Direction"), new("SYNCDATE", "Last Synced"),
            new("ENTITYSYNCSTATUSID", "ENTITYSYNCSTATUSID"), new("LOCATIONID", "LOCATIONID")
        ]);
    }

    public async Task DeleteSyncStatusAsync(int locationId)
    {
        if (locationId == MainWarehouse) throw new UserException("The sync status of this location cannot be deleted.");
        await using var connection = await cloud.OpenAsync();
        int removed = await connection.ExecuteAsync("USP_D_SYNCSTATUS", new { LocationID = locationId }, commandType: CommandType.StoredProcedure);
        if (removed == 0) throw new UserException("This location has no sync status from the cloud to delete.", 404);
    }

    /// <summary>Dispatches stock for the sales of the two test branches, and returns what the procedure reports.</summary>
    public async Task<TaskOutput> ClearTestSalesAsync()
    {
        if (!await TestSales.WaitAsync(0)) throw new UserException("Test sales are being cleared already. Wait until it has finished.", 409);
        try
        {
            logger.LogInformation("Clear test sales, started by {User}", user.UserName);
            await using var connection = database.Connect();
            await connection.OpenAsync();
            await using var transaction = await connection.BeginTransactionAsync();
            // Without the request's cancellation: closing the page must not stop it half way.
            var sets = await Database.ReadSetsAsync(connection, "USP_P_LEFTSALEDISPATCH", new { USERID = user.UserId }, CancellationToken.None, transaction);
            await transaction.CommitAsync();
            var text = new StringBuilder();
            foreach (var set in sets)
            {
                foreach (var row in set.Rows) text.AppendLine(string.Join(", ", row.Where(value => value is not null)));
                text.AppendLine();
            }
            return new TaskOutput(text.Append("Processing completed").ToString());
        }
        finally { TestSales.Release(); }
    }

    public async Task ClearProcedureCacheAsync()
    {
        await using var connection = database.Connect();
        await connection.ExecuteAsync("USP_P_CLEARPROCEDURECACHE", commandType: CommandType.StoredProcedure);
    }
}
