namespace Savior.BuildingBlocks.Security;

public sealed class SlidingWindowRateLimiter
{
    private readonly object _gate = new();
    private readonly Dictionary<string, List<DateTime>> _windows = new();

    public bool IsRateLimited(string key, int limit, TimeSpan window)
    {
        lock (_gate)
        {
            var now = DateTime.UtcNow;
            if (!_windows.TryGetValue(key, out var ts))
            {
                ts = new List<DateTime>();
                _windows[key] = ts;
            }
            var cutoff = now - window;
            ts.RemoveAll(t => t <= cutoff);
            if (ts.Count >= limit) return true;
            ts.Add(now);
            return false;
        }
    }
}

public sealed class LoginLockout
{
    public const int MaxFailedAttempts = 5;
    public static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(15);

    private sealed class Attempt
    {
        public int Count;
        public DateTime LockedUntil;
    }

    private readonly object _gate = new();
    private readonly Dictionary<string, Attempt> _attempts = new();

    public bool RecordFailedAttempt(string identifier)
    {
        lock (_gate)
        {
            if (!_attempts.TryGetValue(identifier, out var a))
            {
                a = new Attempt();
                _attempts[identifier] = a;
            }
            a.Count++;
            if (a.Count >= MaxFailedAttempts)
            {
                a.LockedUntil = DateTime.UtcNow + LockDuration;
                return true;
            }
            return false;
        }
    }

    public void ClearFailedAttempts(string identifier)
    {
        lock (_gate) _attempts.Remove(identifier);
    }

    public (bool Locked, DateTime LockedUntil) IsAccountLocked(string identifier)
    {
        lock (_gate)
        {
            if (!_attempts.TryGetValue(identifier, out var a)) return (false, default);
            if (a.LockedUntil == default || DateTime.UtcNow > a.LockedUntil) return (false, default);
            return (true, a.LockedUntil);
        }
    }
}
