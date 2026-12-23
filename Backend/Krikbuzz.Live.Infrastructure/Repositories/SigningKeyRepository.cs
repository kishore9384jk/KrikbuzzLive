using Microsoft.EntityFrameworkCore;

namespace Krikbuzz.Live.Infrastructure.Repositories;

public class SigningKeyRepository(AppDbContext db) : ISigningKeyRepository
{
    public List<SigningKey> GetPublishable()
    {
        var now = DateTime.UtcNow;
        return db.SigningKeys.AsNoTracking().Where(k => k.IsActive || k.ExpiresAt > now).ToList();
    }
    public Task<SigningKey?> GetActiveAsync(CancellationToken ct) => db.SigningKeys.FirstOrDefaultAsync(k => k.IsActive, ct);
    public Task<List<SigningKey>> GetExpiredAsync(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        return db.SigningKeys.AsNoTracking().Where(k => !k.IsActive && k.ExpiresAt <= now).ToListAsync(ct);
    }
    public void Add(SigningKey key) => db.SigningKeys.Add(key);
    public Task SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
