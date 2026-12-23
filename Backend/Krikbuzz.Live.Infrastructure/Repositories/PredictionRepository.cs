using Microsoft.EntityFrameworkCore;

namespace Krikbuzz.Live.Infrastructure.Repositories;

public class PredictionRepository(AppDbContext db) : IPredictionRepository
{
    public Task<bool> ExistsAsync(Guid userId, string matchId, int innings, int over, CancellationToken ct) =>
        db.Predictions.AnyAsync(p => p.UserId == userId && p.MatchId == matchId && p.Innings == innings && p.Over == over, ct);
    public void Add(Prediction prediction) => db.Predictions.Add(prediction);
    public Task SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);

    public async Task SettleOverAsync(string matchId, int innings, int over, string actualBucket, CancellationToken ct)
    {
        foreach (var bucket in PredictionRules.Buckets)
        {
            var points = PredictionRules.Points(bucket, actualBucket);
            await db.Predictions
                .Where(p => p.MatchId == matchId && p.Innings == innings && p.Over == over && p.Bucket == bucket && !p.IsScored)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Points, points).SetProperty(p => p.IsScored, true), ct);
        }
    }

    public async Task VoidAfterAsync(string matchId, int innings, int over, CancellationToken ct) =>
        await db.Predictions.Where(p => p.MatchId == matchId && p.Innings == innings && p.Over > over && !p.IsScored)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.IsScored, true).SetProperty(p => p.IsVoid, true), ct);

    public async Task<List<LeaderboardRow>> TotalsAsync(string matchId, CancellationToken ct)
    {
        var totals = await db.Predictions.AsNoTracking().Where(p => p.MatchId == matchId && !p.IsVoid)
            .GroupBy(p => p.UserId)
            .Select(g => new { UserId = g.Key, Points = g.Sum(p => p.Points), Correct = g.Count(p => p.Points == 10), Total = g.Count() })
            .ToListAsync(ct);
        var ids = totals.Select(t => t.UserId).ToList();
        var names = await db.Users.AsNoTracking().Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.Name, ct);
        return totals.Select(t => new LeaderboardRow(t.UserId, names[t.UserId], t.Points, t.Correct, t.Total)).ToList();
    }
}
