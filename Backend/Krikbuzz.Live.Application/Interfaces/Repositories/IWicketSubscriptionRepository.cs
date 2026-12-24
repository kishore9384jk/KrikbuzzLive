namespace Krikbuzz.Live.Application.Interfaces;
public interface IWicketSubscriptionRepository
{
    Task<List<WicketSubscription>> ForUserAsync(Guid userId, CancellationToken ct);
    Task<WicketSubscription?> FindAsync(Guid userId, string matchId, string hash, CancellationToken ct);
    Task<WicketSubscription?> OwnedAsync(Guid userId, Guid id, CancellationToken ct);
    void Add(WicketSubscription row);
    void Remove(WicketSubscription row);
    Task SaveAsync(CancellationToken ct);
    Task<List<WicketSubscription>> DueAsync(DateTime now, int count, CancellationToken ct);
    Task<bool> ClaimAsync(Guid id, DateTime now, DateTime lease, CancellationToken ct);
    Task<BallDto?> NextWicketAsync(string matchId, int since, CancellationToken ct);
    Task<bool> AdvanceAsync(Guid id, DateTime lease, int lastSeq, DateTime next, CancellationToken ct);
    Task RemoveExpiredAsync(Guid id, DateTime lease, CancellationToken ct);
}
public interface IAdminMetricsRepository { Task<AdminOverviewDto> OverviewAsync(CancellationToken ct); }
