using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;

namespace Krikbuzz.Live.Infrastructure.Data;

public class DistributedLock(AppDbContext db) : IDistributedLock
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Local = new();

    public async Task<T> ExecuteAsync<T>(string resource, Func<Task<T>> work, CancellationToken ct)
    {
        var sqlServer = db.Database.IsSqlServer();
        var gate = sqlServer ? null : Local.GetOrAdd(resource, _ => new SemaphoreSlim(1, 1));
        if (gate is not null) await gate.WaitAsync(ct);
        try
        {
            db.ChangeTracker.Clear();
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            if (sqlServer)
                await db.Database.ExecuteSqlInterpolatedAsync($@"
                    DECLARE @r int;
                    EXEC @r = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
                    IF @r < 0 THROW 51000, 'Could not acquire application lock.', 1;", ct);
            var result = await work();
            await tx.CommitAsync(ct);
            return result;
        }
        finally { gate?.Release(); }
    }
}
