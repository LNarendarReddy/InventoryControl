using Microsoft.Extensions.Caching.Memory;
using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Modules.Reports;

public record StoredResult(string Id, int UserId, string Title, List<ReportColumn> Columns, ResultTable Table, string? Periodicity);

/// <summary>Keeps the last few results of each user for a short time, so Excel export does not run the report again.</summary>
public class ReportResults(IMemoryCache cache)
{
    private const int PerUser = 3;
    private readonly Dictionary<int, Queue<string>> recent = [];

    public string Add(int userId, string title, List<ReportColumn> columns, ResultTable table, string? periodicity)
    {
        string id = Guid.NewGuid().ToString("N");
        cache.Set(Key(id), new StoredResult(id, userId, title, columns, table, periodicity),
            new MemoryCacheEntryOptions { SlidingExpiration = TimeSpan.FromMinutes(20) });
        lock (recent)
        {
            if (!recent.TryGetValue(userId, out var ids)) recent[userId] = ids = new Queue<string>();
            ids.Enqueue(id);
            while (ids.Count > PerUser) cache.Remove(Key(ids.Dequeue()));
        }
        return id;
    }

    public StoredResult? Find(string id, int userId) =>
        cache.TryGetValue(Key(id), out StoredResult? result) && result!.UserId == userId ? result : null;

    private static string Key(string id) => $"report-result:{id}";
}