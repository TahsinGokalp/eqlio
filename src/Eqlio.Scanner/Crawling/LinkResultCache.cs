using System.Collections.Concurrent;

namespace Eqlio.Scanner.Crawling;

/// <summary>
/// Results of links to other sites, kept by a worker for a while, so that a link many scans find is not asked for
/// again each time. Refusals by the target checks are not kept: they depend on the worker's settings.
/// </summary>
public sealed class LinkResultCache(TimeSpan lifetime)
{
    private const int MaxEntries = 50_000;

    private readonly ConcurrentDictionary<string, (LinkResponse Response, DateTimeOffset Expires)> _entries = new(StringComparer.Ordinal);

    public bool TryGet(string url, out LinkResponse response)
    {
        if (_entries.TryGetValue(url, out var entry) && entry.Expires > DateTimeOffset.UtcNow)
        {
            response = entry.Response;
            return true;
        }

        response = null!;
        return false;
    }

    public void Set(string url, LinkResponse response)
    {
        if (lifetime <= TimeSpan.Zero || response.Failure == LinkFailure.Blocked)
        {
            return;
        }

        if (_entries.Count >= MaxEntries)
        {
            var now = DateTimeOffset.UtcNow;
            foreach (var (key, entry) in _entries)
            {
                if (entry.Expires <= now)
                {
                    _entries.TryRemove(key, out _);
                }
            }

            if (_entries.Count >= MaxEntries)
            {
                _entries.Clear();
            }
        }

        // Anchors are not checked on other sites, so they are not kept.
        _entries[url] = (response with { Anchors = null }, DateTimeOffset.UtcNow + lifetime);
    }
}
