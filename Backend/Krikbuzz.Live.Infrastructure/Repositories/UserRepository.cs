using Microsoft.EntityFrameworkCore;

namespace Krikbuzz.Live.Infrastructure.Repositories;

public class UserRepository(AppDbContext db) : IUserRepository
{
    public Task<User?> FindByEmailAsync(string email, CancellationToken ct) => db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
    public Task<User?> FindByIdAsync(Guid id, CancellationToken ct) => db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
    public void Add(User user) => db.Users.Add(user);
    public void AddToken(RefreshToken token) => db.RefreshTokens.Add(token);
    public Task<RefreshToken?> FindTokenAsync(string hash, CancellationToken ct) =>
        db.RefreshTokens.AsNoTracking().FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

    /// <summary>Compare-and-set: only one concurrent caller can revoke a given token.</summary>
    public async Task<bool> TryRevokeAsync(Guid tokenId, string? replacedByHash, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        return await db.RefreshTokens.Where(t => t.Id == tokenId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now)
                                      .SetProperty(t => t.ReplacedByTokenHash, replacedByHash), ct) == 1;
    }

    public async Task RevokeAllAsync(Guid userId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        await db.RefreshTokens.Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), ct);
    }

    public async Task<T> InTransactionAsync<T>(Func<Task<T>> work, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var result = await work();
        await tx.CommitAsync(ct);
        return result;
    }

    public Task SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
