using Microsoft.EntityFrameworkCore;

namespace Krikbuzz.Live.Infrastructure.Repositories;

/// <summary>
/// Durable, cross-instance sliding window. The per-user transaction lock is shared by all
/// SQL Server instances, and is released before the remote AI moderation call.
/// </summary>
public sealed class DatabaseChatRateLimiter(AppDbContext db, IDistributedLock locks, TimeProvider time) : IChatRateLimiter
{
    public Task<bool> TryAcquireAsync(Guid userId, CancellationToken ct) =>
        locks.ExecuteAsync("chat-rate:" + userId, async () =>
        {
            var now = time.GetUtcNow().UtcDateTime;
            var cutoff = now.AddSeconds(-10);
            await db.ChatRateAttempts.Where(a => a.UserId == userId && a.CreatedAt <= cutoff).ExecuteDeleteAsync(ct);
            if (await db.ChatRateAttempts.CountAsync(a => a.UserId == userId, ct) >= 5) return false;
            db.ChatRateAttempts.Add(new ChatRateAttempt { UserId = userId, CreatedAt = now });
            await db.SaveChangesAsync(ct);
            return true;
        }, ct);
}
