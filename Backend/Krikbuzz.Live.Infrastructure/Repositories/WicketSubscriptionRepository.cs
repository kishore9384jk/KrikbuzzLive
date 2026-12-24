using Microsoft.EntityFrameworkCore;
namespace Krikbuzz.Live.Infrastructure.Repositories;
public sealed class WicketSubscriptionRepository(AppDbContext db) : IWicketSubscriptionRepository
{
    public Task<List<WicketSubscription>> ForUserAsync(Guid userId, CancellationToken ct) =>
        db.WicketSubscriptions.AsNoTracking().Where(x => x.UserId == userId).ToListAsync(ct);
    public Task<WicketSubscription?> FindAsync(Guid userId, string matchId, string hash, CancellationToken ct) =>
        db.WicketSubscriptions.FirstOrDefaultAsync(x => x.UserId == userId && x.MatchId == matchId && x.EndpointHash == hash, ct);
    public Task<WicketSubscription?> OwnedAsync(Guid userId, Guid id, CancellationToken ct) =>
        db.WicketSubscriptions.FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id, ct);
    public void Add(WicketSubscription row) => db.WicketSubscriptions.Add(row);
    public void Remove(WicketSubscription row) => db.WicketSubscriptions.Remove(row);
    public Task SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
    public Task<List<WicketSubscription>> DueAsync(DateTime now, int count, CancellationToken ct) =>
        db.WicketSubscriptions.AsNoTracking().Where(x => x.NextAttemptAt <= now).OrderBy(x => x.NextAttemptAt).ThenBy(x => x.Id).Take(count).ToListAsync(ct);
    public async Task<bool> ClaimAsync(Guid id, DateTime now, DateTime lease, CancellationToken ct) =>
        await db.WicketSubscriptions.Where(x => x.Id == id && x.NextAttemptAt <= now)
            .ExecuteUpdateAsync(x => x.SetProperty(s => s.NextAttemptAt, lease), ct) == 1;
    public async Task<BallDto?> NextWicketAsync(string matchId, int since, CancellationToken ct)
    {
        var row = await (from b in db.Balls.AsNoTracking()
                         join i in db.Innings.AsNoTracking() on b.InningsId equals i.Id
                         where b.MatchId == matchId && b.Seq > since && b.Wicket
                         orderby b.Seq
                         select new { Ball = b, i.InningsNumber }).FirstOrDefaultAsync(ct);
        return row is null ? null : BallDto.From(row.Ball, row.InningsNumber);
    }
    public async Task<bool> AdvanceAsync(Guid id, DateTime lease, int lastSeq, DateTime next, CancellationToken ct) =>
        await db.WicketSubscriptions.Where(x => x.Id == id && x.NextAttemptAt == lease)
            .ExecuteUpdateAsync(x => x.SetProperty(s => s.LastSeq, lastSeq).SetProperty(s => s.NextAttemptAt, next), ct) == 1;
    public async Task RemoveExpiredAsync(Guid id, DateTime lease, CancellationToken ct) =>
        _ = await db.WicketSubscriptions.Where(x => x.Id == id && x.NextAttemptAt == lease).ExecuteDeleteAsync(ct);
}

public sealed class AdminMetricsRepository(AppDbContext db) : IAdminMetricsRepository
{
    public async Task<AdminOverviewDto> OverviewAsync(CancellationToken ct) => new(
        await db.Teams.CountAsync(ct), await db.Players.CountAsync(ct),
        await db.Users.CountAsync(u => u.Role == Roles.Fan, ct), await db.Users.CountAsync(u => u.Role == Roles.Admin, ct),
        await db.Matches.CountAsync(m => m.Status == MatchStatus.Scheduled, ct),
        await db.Matches.CountAsync(m => m.Status == MatchStatus.Live, ct),
        await db.Matches.CountAsync(m => m.Status == MatchStatus.Completed, ct),
        await db.Balls.LongCountAsync(ct), await db.Predictions.LongCountAsync(ct), await db.ChatMessages.LongCountAsync(ct),
        await db.Balls.LongCountAsync(x => !x.AiCommentaryGenerated, ct),
        await db.Balls.LongCountAsync(x => x.AiCommentaryGenerated, ct),
        await db.WicketSubscriptions.LongCountAsync(ct));
}
