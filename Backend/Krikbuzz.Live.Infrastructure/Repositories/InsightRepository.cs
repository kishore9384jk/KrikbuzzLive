using Microsoft.EntityFrameworkCore;

namespace Krikbuzz.Live.Infrastructure.Repositories;

public sealed class InsightRepository(AppDbContext db) : IInsightRepository
{
    public void Add(InningsInsight insight) => db.InningsInsights.Add(insight);
    public Task<InningsInsight?> SummaryAsync(string matchId, int innings, CancellationToken ct) =>
        db.InningsInsights.AsNoTracking().FirstOrDefaultAsync(x => x.MatchId == matchId && x.InningsNumber == innings, ct);

    public async Task<List<CommentaryWork>> PendingBallsAsync(DateTime now, int count, CancellationToken ct)
    {
        var rows = await (from b in db.Balls.AsNoTracking()
                          join i in db.Innings.AsNoTracking() on b.InningsId equals i.Id
                          where !b.AiCommentaryGenerated && b.CommentaryNextAttemptAt <= now
                          orderby b.CommentaryNextAttemptAt, b.Id
                          select new { Ball = b, i.InningsNumber }).Take(count).ToListAsync(ct);
        return rows.Select(x => new CommentaryWork(x.Ball.Id, BallDto.From(x.Ball, x.InningsNumber))).ToList();
    }

    public async Task<bool> ClaimBallAsync(long id, DateTime now, DateTime leaseUntil, CancellationToken ct) =>
        await db.Balls.Where(b => b.Id == id && !b.AiCommentaryGenerated && b.CommentaryNextAttemptAt <= now)
            .ExecuteUpdateAsync(s => s.SetProperty(b => b.CommentaryNextAttemptAt, leaseUntil), ct) == 1;

    public async Task<bool> CompleteBallAsync(long id, string line, DateTime leaseUntil, CancellationToken ct) =>
        await db.Balls.Where(b => b.Id == id && !b.AiCommentaryGenerated && b.CommentaryNextAttemptAt == leaseUntil)
            .ExecuteUpdateAsync(s => s.SetProperty(b => b.Commentary, line).SetProperty(b => b.AiCommentaryGenerated, true), ct) == 1;

    public Task<List<InningsInsight>> PendingSummariesAsync(DateTime now, int count, CancellationToken ct) =>
        db.InningsInsights.AsNoTracking().Where(x => !x.AiGenerated && x.NextAttemptAt <= now)
            .OrderBy(x => x.NextAttemptAt).ThenBy(x => x.Id).Take(count).ToListAsync(ct);

    public async Task<bool> ClaimSummaryAsync(int id, DateTime now, DateTime leaseUntil, CancellationToken ct) =>
        await db.InningsInsights.Where(x => x.Id == id && !x.AiGenerated && x.NextAttemptAt <= now)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.NextAttemptAt, leaseUntil), ct) == 1;
    public async Task<bool> CompleteSummaryAsync(int id, string[] highlights, DateTime leaseUntil, CancellationToken ct) =>
        await db.InningsInsights.Where(x => x.Id == id && !x.AiGenerated && x.NextAttemptAt == leaseUntil)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Highlight1, highlights[0]).SetProperty(x => x.Highlight2, highlights[1])
                .SetProperty(x => x.Highlight3, highlights[2]).SetProperty(x => x.AiGenerated, true), ct) == 1;
}
