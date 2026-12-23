namespace Krikbuzz.Live.Application.Interfaces;

public interface IUserRepository
{
    Task<User?> FindByEmailAsync(string email, CancellationToken ct);
    Task<User?> FindByIdAsync(Guid id, CancellationToken ct);
    void Add(User user);
    void AddToken(RefreshToken token);
    Task<RefreshToken?> FindTokenAsync(string hash, CancellationToken ct);
    Task<bool> TryRevokeAsync(Guid tokenId, string? replacedByHash, CancellationToken ct);
    Task RevokeAllAsync(Guid userId, CancellationToken ct);
    Task<T> InTransactionAsync<T>(Func<Task<T>> work, CancellationToken ct);
    Task SaveAsync(CancellationToken ct);
}
