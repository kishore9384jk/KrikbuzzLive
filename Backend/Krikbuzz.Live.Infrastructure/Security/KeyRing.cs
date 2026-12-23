using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace Krikbuzz.Live.Infrastructure.Security;

public record PublishedKey(string KeyId, RsaSecurityKey Key, RSAParameters Parameters, DateTime? ExpiresAt);

/// <summary>In-memory snapshot of the key table. Backs both JWKS and token validation.</summary>
public class KeyRing(IServiceScopeFactory scopes, RSAKeyManager manager)
{
    private readonly object _reloadGate = new();
    private volatile IReadOnlyList<PublishedKey> _public = [];
    private volatile SigningCredentials? _signing;
    private long _lastLoad;

    public SigningCredentials Signing => _signing ?? throw new InvalidOperationException("Signing key is not loaded.");
    public IReadOnlyList<PublishedKey> PublicKeys => _public.Where(k => k.ExpiresAt is null || k.ExpiresAt > DateTime.UtcNow).ToList();

    public IEnumerable<SecurityKey> Resolve(string? kid)
    {
        var found = PublicKeys.Where(k => k.KeyId == kid).Select(k => (SecurityKey)k.Key).ToList();
        // Another instance may have just rotated; reload at most every five seconds.
        if (found.Count == 0 && Environment.TickCount64 - Interlocked.Read(ref _lastLoad) > 5000)
        {
            Reload();
            found = PublicKeys.Where(k => k.KeyId == kid).Select(k => (SecurityKey)k.Key).ToList();
        }
        return found;
    }

    public void Reload()
    {
        lock (_reloadGate)
        {
            using var scope = scopes.CreateScope();
            var rows = scope.ServiceProvider.GetRequiredService<ISigningKeyRepository>().GetPublishable();
            _public = rows.Select(row =>
            {
                using var rsa = RSA.Create();
                rsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(row.PublicKey), out _);
                var p = rsa.ExportParameters(false);
                return new PublishedKey(row.KeyId, new RsaSecurityKey(p) { KeyId = row.KeyId }, p, row.ExpiresAt);
            }).ToList();

            var active = rows.FirstOrDefault(r => r.IsActive);
            if (active is not null && _signing?.Key.KeyId != active.KeyId)
                _signing = new SigningCredentials(
                    new RsaSecurityKey(manager.LoadPrivate(active.ProtectedPrivateKeyReference)) { KeyId = active.KeyId },
                    SecurityAlgorithms.RsaSha256);
            Interlocked.Exchange(ref _lastLoad, Environment.TickCount64);
        }
    }
}
