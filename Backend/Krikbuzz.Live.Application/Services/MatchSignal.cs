using System.Collections.Concurrent;

namespace Krikbuzz.Live.Application.Services;

/// <summary>A wake-up hint only. The database remains the source of truth.</summary>
public class MatchSignal
{
    private readonly ConcurrentDictionary<string, TaskCompletionSource> _waiters = new();
    public Task Next(string matchId) =>
        _waiters.GetOrAdd(matchId, _ => new(TaskCreationOptions.RunContinuationsAsynchronously)).Task;
    public void Pulse(string matchId)
    {
        if (_waiters.TryRemove(matchId, out var waiter)) waiter.TrySetResult();
    }
}
