using System.Data;
using Dapper;
using Microsoft.Extensions.Caching.Memory;

namespace NSRetail.Web.Api.Core;

public record Branch(int Id, string Name, bool IsWarehouse);
public record Category(int Id, string Name);
public record Supplier(int Id, string Name);
public record ItemCode(int ItemCodeId, int ItemId, string Code, string SkuCode, string Name);

/// <summary>Master lists shared by all modules. Refresh Data clears them, as in the Windows app.</summary>
public class LookupService(Database database, IMemoryCache cache)
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(2); // Sync interval of the Windows app.
    private int generation;

    public Task<List<Branch>> BranchesAsync(string? db, bool includeDeleted) => ReadAsync($"branches:{includeDeleted}", db,
        "USP_R_BRANCH", new { IncludeDeleted = includeDeleted },
        row => new Branch((int)row.BRANCHID, (string)row.BRANCHNAME, Convert.ToBoolean(row.ISWAREHOUSE)));

    public Task<List<Category>> CategoriesAsync(string? db) => ReadAsync("categories", db, "USP_R_CATEGORY", null,
        row => new Category((int)row.CATEGORYID, (string)row.CATEGORYNAME));

    public Task<List<Supplier>> SuppliersAsync(string? db) => ReadAsync("suppliers", db, "USP_R_DEALER", null,
        row => new Supplier((int)row.DEALERID, (string?)row.DEALERNAME ?? ""));

    public Task<List<ItemCode>> ItemCodesAsync(string? db)
    {
        return cache.GetOrCreateAsync(Key("items", db), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = Lifetime;
            await using var connection = database.Connect(db);
            using var sets = await connection.QueryMultipleAsync("USP_R_ITEMCODES", new { CATEGORYID = 0 },
                commandType: CommandType.StoredProcedure, commandTimeout: 120);
            sets.Read(buffered: false).Count();
            return sets.Read(buffered: false).Select(row => new ItemCode((int)row.ITEMCODEID, (int)row.ITEMID,
                (string?)row.ITEMCODE ?? "", (string?)row.SKUCODE ?? "", (string?)row.ITEMNAME ?? "")).ToList();
        })!;
    }

    public void Clear() => Interlocked.Increment(ref generation);

    private string Key(string name, string? db) => $"lookup:{generation}:{db}:{name}";

    private Task<List<T>> ReadAsync<T>(string name, string? db, string procedure, object? parameters, Func<dynamic, T> map) =>
        cache.GetOrCreateAsync(Key(name, db), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = Lifetime;
            await using var connection = database.Connect(db);
            var rows = await connection.QueryAsync(procedure, parameters, commandType: CommandType.StoredProcedure);
            return rows.Select(row => (T)map(row)).ToList();
        })!;
}