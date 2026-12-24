using System.Security.Cryptography;
using System.Text;

namespace Krikbuzz.Live.Application.Services;
public sealed class WicketSubscriptionService(IWicketSubscriptionRepository subscriptions, IMatchRepository matches,
    IDistributedLock locks, PushOptions config)
{
    public PushConfigurationDto Configuration() => new(config.Enabled && !string.IsNullOrWhiteSpace(config.Subject)
        && !string.IsNullOrWhiteSpace(config.PublicKey) && !string.IsNullOrWhiteSpace(config.PrivateKey),
        config.Enabled && !string.IsNullOrWhiteSpace(config.PublicKey) ? config.PublicKey : null);

    // Restrict outbound connections to known browser push providers; reject arbitrary user-supplied URLs.
    // Redirect following is also disabled in the infrastructure HTTP client.
    public static bool ValidEndpoint(string endpoint)
    {
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps
            || !uri.IsDefaultPort || uri.UserInfo.Length != 0 || uri.Fragment.Length != 0 || uri.AbsolutePath == "/") return false;
        var h = uri.IdnHost.ToLowerInvariant();
        return h == "fcm.googleapis.com" || h == "updates.push.services.mozilla.com" ||
            h == "web.push.apple.com" || h.EndsWith(".push.apple.com", StringComparison.Ordinal)
            || h.EndsWith(".notify.windows.com", StringComparison.Ordinal);
    }

    private static byte[]? Decode(string value)
    {
        try
        {
            if (value.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))) return null;
            var s = value.Replace('-', '+').Replace('_', '/');
            return Convert.FromBase64String(s.PadRight((s.Length + 3) / 4 * 4, '='));
        }
        catch (FormatException) { return null; }
    }
    private static PushSubscriptionDto ToDto(WicketSubscription row) => new(row.Id, row.MatchId, row.CreatedAt);

    public Task<PushSubscriptionDto> SubscribeAsync(Guid userId, string matchId, PushSubscribeDto dto, CancellationToken ct)
    {
        if (!Configuration().Enabled) throw new AppException(503, "Push notifications are not configured.");
        if (!ValidEndpoint(dto.Endpoint) || Decode(dto.Keys.P256dh) is not { Length: 65 } key || key[0] != 4 ||
            Decode(dto.Keys.Auth) is not { Length: 16 }) throw AppException.BadRequest("Invalid browser push subscription.");
        // Validate the public point before storing it.
        try
        {
            using var ec = ECDiffieHellman.Create(new ECParameters
            { Curve = ECCurve.NamedCurves.nistP256, Q = new ECPoint { X = key[1..33], Y = key[33..65] } });
        }
        catch (CryptographicException) { throw AppException.BadRequest("Invalid subscription encryption key."); }
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(dto.Endpoint)));
        return locks.ExecuteAsync($"push-user:{userId}", async () =>
        {
            if (await matches.GetAsync(matchId, ct) is null) throw AppException.NotFound("Match not found.");
            var row = await subscriptions.FindAsync(userId, matchId, hash, ct);
            if (row is null)
            {
                if ((await subscriptions.ForUserAsync(userId, ct)).Count >= Math.Clamp(config.MaxSubscriptionsPerUser, 1, 50))
                    throw new AppException(429, "Subscription limit reached.");
                row = new WicketSubscription { UserId = userId, MatchId = matchId, EndpointHash = hash,
                    Endpoint = dto.Endpoint, LastSeq = await matches.MaxSeqAsync(matchId, ct) };
                subscriptions.Add(row);
            }
            row.P256dh = dto.Keys.P256dh; row.Auth = dto.Keys.Auth;
            row.NextAttemptAt = DateTime.UtcNow;
            await subscriptions.SaveAsync(ct);
            return ToDto(row);
        }, ct);
    }

    public async Task<List<PushSubscriptionDto>> ListAsync(Guid userId, CancellationToken ct) =>
        (await subscriptions.ForUserAsync(userId, ct)).Select(ToDto).ToList();

    public Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken ct) =>
        locks.ExecuteAsync($"push-user:{userId}", async () =>
        {
            var row = await subscriptions.OwnedAsync(userId, id, ct) ?? throw AppException.NotFound("Subscription not found.");
            subscriptions.Remove(row);
            await subscriptions.SaveAsync(ct);
            return true;
        }, ct);
}
