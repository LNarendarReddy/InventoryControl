using System.Data;
using Dapper;
using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Modules.UserAccess;

/// <summary>Reads and changes the access of a user or a role, as frmAccessList of the Windows app.</summary>
public class AccessListService(Database database, AccessService access, CurrentUser user, UserService users)
{
    public async Task<AccessList> ForUserAsync(int userId)
    {
        await users.FindAsync(userId);
        return await ReadAsync(0, userId);
    }

    public async Task<AccessList> ForRoleAsync(int roleId)
    {
        await CheckRoleAsync(roleId);
        return await ReadAsync(roleId, 0);
    }

    public async Task SaveForUserAsync(int userId, AccessChange change)
    {
        await SaveAsync(await ForUserAsync(userId), null, userId, change, applyToUsers: false);
        access.Forget(userId);
    }

    public async Task SaveForRoleAsync(int roleId, AccessChange change)
    {
        await SaveAsync(await ForRoleAsync(roleId), roleId, null, change, change.ApplyToUsers);
        if (change.ApplyToUsers) access.ForgetAll();
    }

    private async Task CheckRoleAsync(int roleId)
    {
        if (!(await users.RolesAsync()).Any(role => role.Id == roleId)) throw new UserException("This role does not exist.", 404);
    }

    private async Task<AccessList> ReadAsync(int roleId, int userId)
    {
        await using var connection = database.Connect();
        // In USP_R_HASACCESS 0 means every role or user, so only one of the two is 0 here.
        using var sets = await connection.QueryMultipleAsync("USP_R_HASACCESS", new { RoleID = roleId, UserID = userId }, commandType: CommandType.StoredProcedure);
        var items = (await sets.ReadAsync()).Select(row => new AccessItem((int)row.WORKFLOWID, (int?)row.PARENTWORKFLOWID, (string?)row.WORKFLOWTEXT ?? "",
            (int?)row.ViewActionID, (int?)row.CreateActionID, (int?)row.UpdateActionID, (int?)row.DeleteActionID, (int?)row.ExecuteActionID)).ToList();
        await sets.ReadAsync(); // The same access again, one row for each action.
        return new AccessList(items, (await sets.ReadAsync()).Select(row => (int)row.WORKFLOWACTIONID).Distinct().ToList());
    }

    private async Task SaveAsync(AccessList current, int? roleId, int? userId, AccessChange change, bool applyToUsers)
    {
        int[] added = change.Added ?? [], removed = change.Removed ?? [];
        if (added.Length + removed.Length == 0) throw new UserException("No changes found to save.");
        var known = current.Items.SelectMany(item => new[] { item.View, item.Create, item.Update, item.Delete, item.Execute }).OfType<int>().ToHashSet();
        if (added.Concat(removed).Any(id => !known.Contains(id)) || added.Intersect(removed).Any()) throw new UserException("The access list is not valid.");

        await using var connection = database.Connect();
        await connection.OpenAsync();
        // The procedure first adds and then removes, so an error half way must not leave a part of the change.
        await using var transaction = await connection.BeginTransactionAsync();
        await connection.ExecuteAsync("USP_C_HASACCESS", new
        {
            RoleID = roleId, UserID = userId, AddedAccessList = string.Join(",", added), RemovedAccessList = string.Join(",", removed),
            ApplyToUsers = applyToUsers, ChangedByUserID = user.UserId
        }, transaction, commandType: CommandType.StoredProcedure);
        await transaction.CommitAsync();
    }
}
