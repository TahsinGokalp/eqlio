using System.Collections.Concurrent;

namespace Eqlio.Api.Accounts;

/// <summary>
/// Counts failed attempts per key in memory (for example a client address and an account) and blocks a key for a
/// while once it reaches its limit. Kept per process: a restart clears it, which only shortens a block.
/// </summary>
public sealed class AttemptTracker(TimeProvider time)
{
    // Expired entries are swept once the table grows past this, so many senders cannot grow it without bound.
    private const int SweepThreshold = 10_000;

    private readonly ConcurrentDictionary<string, Entry> _entries = new(StringComparer.Ordinal);

    /// <summary>Whether <paramref name="key"/> has reached <paramref name="limit"/> and is still blocked.</summary>
    public bool IsBlocked(string key, int limit) => RetryAfter(key, limit) is not null;

    /// <summary>How long <paramref name="key"/> stays blocked, or null when it is not blocked.</summary>
    public TimeSpan? RetryAfter(string key, int limit)
    {
        if (!_entries.TryGetValue(key, out var entry))
        {
            return null;
        }

        var now = time.GetUtcNow();
        if (entry.Until <= now)
        {
            _entries.TryRemove(KeyValuePair.Create(key, entry));
            return null;
        }

        return entry.Count >= limit ? entry.Until - now : null;
    }

    /// <summary>
    /// Records a failure. Failures are counted within <paramref name="window"/> from the first one; the one that
    /// reaches <paramref name="limit"/> blocks the key for <paramref name="blockFor"/> from now.
    /// </summary>
    public void RecordFailure(string key, int limit, TimeSpan window, TimeSpan blockFor)
    {
        var now = time.GetUtcNow();
        _entries.AddOrUpdate(
            key,
            _ => limit <= 1 ? new Entry(1, now + blockFor) : new Entry(1, now + window),
            (_, entry) =>
            {
                if (entry.Until <= now)
                {
                    return limit <= 1 ? new Entry(1, now + blockFor) : new Entry(1, now + window);
                }

                var count = entry.Count + 1;
                return count == limit ? new Entry(count, now + blockFor) : entry with { Count = count };
            });

        if (_entries.Count > SweepThreshold)
        {
            foreach (var (staleKey, entry) in _entries)
            {
                if (entry.Until <= now)
                {
                    _entries.TryRemove(KeyValuePair.Create(staleKey, entry));
                }
            }
        }
    }

    /// <summary>Forgets the failures of <paramref name="key"/>, for example after a successful sign-in.</summary>
    public void Reset(string key) => _entries.TryRemove(key, out _);

    private sealed record Entry(int Count, DateTimeOffset Until);
}
