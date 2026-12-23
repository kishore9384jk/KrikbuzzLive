using System.Collections.Concurrent;

namespace Krikbuzz.Live.Application.Helpers;

/// <summary>Exact sliding log: at most <c>limit</c> hits per key within <c>window</c>. Per application instance.</summary>
public class SlidingWindowLimiter(int limit, TimeSpan window, TimeProvider time)
{
    private readonly ConcurrentDictionary<Guid, Queue<DateTimeOffset>> _hits = new();

    public bool TryAcquire(Guid key)
    {
        var queue = _hits.GetOrAdd(key, _ => new());
        lock (queue)
        {
            var now = time.GetUtcNow();
            while (queue.Count > 0 && now - queue.Peek() >= window) queue.Dequeue();
            if (queue.Count >= limit) return false;
            queue.Enqueue(now);
            return true;
        }
    }
}
