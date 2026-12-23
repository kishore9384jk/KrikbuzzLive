namespace Krikbuzz.Live.Application.Interfaces;

public interface ISigningKeyRepository
{
    List<SigningKey> GetPublishable();
    Task<SigningKey?> GetActiveAsync(CancellationToken ct);
    Task<List<SigningKey>> GetExpiredAsync(CancellationToken ct);
    void Add(SigningKey key);
    Task SaveAsync(CancellationToken ct);
}
