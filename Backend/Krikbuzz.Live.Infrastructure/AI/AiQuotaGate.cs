namespace Krikbuzz.Live.Infrastructure.AI;

/// <summary>Single-process, conservative rolling windows. Not a substitute for the provider's own organization quota.
/// All scopes share this singleton. Reserve capacity for foreground interactions.</summary>
public sealed class AiQuotaGate(TimeProvider clock)
{
    private sealed class State
    {
        public readonly Queue<DateTimeOffset> Minute = new();
        public readonly Queue<DateTimeOffset> Day = new();
        public DateTimeOffset BlockedUntil;
        public DateTimeOffset BackgroundUntil;
        public int Failures;
        public string LastStatus = "not-called";
    }
    private readonly Dictionary<string, State> states = new(StringComparer.OrdinalIgnoreCase);
    private readonly object sync = new();
    private State Get(string provider)
    {
        if (!states.TryGetValue(provider, out var s)) states[provider] = s = new();
        return s;
    }
    private void Prune(State s, DateTimeOffset now)
    {
        while (s.Minute.TryPeek(out var min) && min <= now.AddMinutes(-1)) s.Minute.Dequeue();
        while (s.Day.TryPeek(out var day) && day <= now.AddDays(-1)) s.Day.Dequeue();
    }
    public bool Available(string provider, int rpm, int rpd, int reserveMinute, int reserveDay, bool background, bool acquire, int backgroundInterval)
    {
        lock (sync)
        {
            var now = clock.GetUtcNow();
            var s = Get(provider);
            Prune(s, now);
            var minuteLimit = Math.Max(0, rpm - (background ? Math.Max(0, reserveMinute) : 0));
            var dayLimit = Math.Max(0, rpd - (background ? Math.Max(0, reserveDay) : 0));
            if (now < s.BlockedUntil || (background && now < s.BackgroundUntil) ||
                s.Minute.Count >= minuteLimit || s.Day.Count >= dayLimit) return false;
            if (acquire)
            {
                s.Minute.Enqueue(now);
                s.Day.Enqueue(now);
                if (background) s.BackgroundUntil = now.AddSeconds(Math.Max(1, backgroundInterval));
            }
            return true;
        }
    }
    public void Success(string provider)
    {
        lock (sync)
        {
            var s = Get(provider);
            s.Failures = 0;
            s.LastStatus = "ok";
        }
    }
    public void Failure(string provider, string status, TimeSpan? retryAfter = null, bool permanent = false)
    {
        lock (sync)
        {
            var now = clock.GetUtcNow();
            var s = Get(provider);
            s.LastStatus = status;
            s.Failures = Math.Min(8, s.Failures + 1);
            var delay = permanent ? TimeSpan.FromMinutes(15) :
                TimeSpan.FromSeconds(Math.Min(3600, 60 * Math.Pow(2, s.Failures - 1)));
            if (retryAfter is { } retry && retry > delay) delay = retry;
            var until = now.Add(delay);
            if (until > s.BlockedUntil) s.BlockedUntil = until;
        }
    }
    public object Status(string provider)
    {
        lock (sync)
        {
            var s = Get(provider);
            var now = clock.GetUtcNow();
            Prune(s, now);
            return new { provider, s.LastStatus, requestsLastMinute = s.Minute.Count,
                requestsLast24Hours = s.Day.Count, blockedUntil = s.BlockedUntil > now ? (DateTimeOffset?)s.BlockedUntil : null };
        }
    }
}
