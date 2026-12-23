namespace Krikbuzz.Live.Application.Interfaces;

public interface IDistributedLock
{
    /// <summary>Runs work in a transaction while holding an exclusive named lock.</summary>
    Task<T> ExecuteAsync<T>(string resource, Func<Task<T>> work, CancellationToken ct);
}

