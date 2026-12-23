using Microsoft.Extensions.Options;

namespace Krikbuzz.Live.Infrastructure.BackgroundServices;

/// <summary>Rotates only when the active key is old enough, so restarts never rotate.</summary>
public class KeyRotationService(IServiceScopeFactory scopes, RSAKeyManager manager, KeyRing ring,
    IOptions<JwtOptions> options, ILogger<KeyRotationService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(60));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try { await EnsureKeyAsync(stoppingToken); }
            catch (Exception ex) when (ex is not OperationCanceledException) { logger.LogError(ex, "Key rotation failed"); }
        }
    }

    public async Task EnsureKeyAsync(CancellationToken ct)
    {
        await using (var scope = scopes.CreateAsyncScope())
        {
            var repo = scope.ServiceProvider.GetRequiredService<ISigningKeyRepository>();
            var locks = scope.ServiceProvider.GetRequiredService<IDistributedLock>();
            await locks.ExecuteAsync("signing-keys", async () =>
            {
                var active = await repo.GetActiveAsync(ct);
                if (active is not null && active.CreatedAt > DateTime.UtcNow.AddDays(-options.Value.KeyRotationDays))
                    return true;
                if (active is not null)
                {
                    active.IsActive = false;
                    active.ExpiresAt = DateTime.UtcNow.AddMinutes(options.Value.AccessTokenMinutes + 5);
                    await repo.SaveAsync(ct);
                }
                var key = manager.Create();
                repo.Add(key);
                await repo.SaveAsync(ct);
                logger.LogInformation("Created signing key {KeyId}", key.KeyId);
                return true;
            }, ct);
            foreach (var old in await repo.GetExpiredAsync(ct)) manager.Delete(old.ProtectedPrivateKeyReference);
        }
        ring.Reload();
    }
}
