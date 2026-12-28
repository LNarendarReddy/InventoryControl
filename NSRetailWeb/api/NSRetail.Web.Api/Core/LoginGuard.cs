using System.Net;
using Microsoft.Extensions.Caching.Memory;

namespace NSRetail.Web.Api.Core;

/// <summary>
/// Limits failed sign-ins, because the page can be opened from the internet. An attempt is counted before the password is
/// checked, so many attempts at the same time cannot pass the limit. It affects only this application, not the Windows app.
/// </summary>
public class LoginGuard(IMemoryCache cache)
{
    private class Counter { public int Value; }

    private readonly object gate = new();

    // A branch or office shares one internet address, so the limit for an address is higher than for a user.
    private static (string Key, int Limit, int Minutes)[] Limits(IPAddress? address, string userName) =>
    [
        ($"login:{address}:{userName}", 5, 5),
        ($"login:user:{userName}", 20, 15),
        ($"login:address:{address}", 50, 15)
    ];

    public void Start(IPAddress? address, string userName)
    {
        lock (gate)
        {
            var counters = Limits(address, userName).Select(limit => (limit, counter: cache.GetOrCreate(limit.Key, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(limit.Minutes);
                return new Counter();
            })!)).ToList();
            foreach (var (limit, counter) in counters)
                if (counter.Value >= limit.Limit)
                    throw new UserException($"Too many failed attempts. Try again in {limit.Minutes} minutes.", 429);
            foreach (var (_, counter) in counters) counter.Value++;
        }
    }

    /// <summary>A correct sign-in clears the user's own count and takes back the attempt counted for the address.</summary>
    public void Succeeded(IPAddress? address, string userName)
    {
        lock (gate)
        {
            cache.Remove($"login:{address}:{userName}");
            foreach (string key in new[] { $"login:user:{userName}", $"login:address:{address}" })
                if (cache.TryGetValue(key, out Counter? counter) && counter!.Value > 0) counter.Value--;
        }
    }
}