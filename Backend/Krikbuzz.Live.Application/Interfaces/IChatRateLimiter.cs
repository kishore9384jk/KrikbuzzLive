namespace Krikbuzz.Live.Application.Interfaces;

public interface IChatRateLimiter
{
    Task<bool> TryAcquireAsync(Guid userId, CancellationToken ct);
}
