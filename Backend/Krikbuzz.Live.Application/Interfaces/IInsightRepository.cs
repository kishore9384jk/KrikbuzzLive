namespace Krikbuzz.Live.Application.Interfaces;

public record CommentaryWork(long Id, BallDto Ball);

public interface IInsightRepository
{
    void Add(InningsInsight insight);
    Task<InningsInsight?> SummaryAsync(string matchId, int innings, CancellationToken ct);
    Task<List<CommentaryWork>> PendingBallsAsync(DateTime now, int count, CancellationToken ct);
    Task<bool> ClaimBallAsync(long id, DateTime now, DateTime leaseUntil, CancellationToken ct);
    Task<bool> CompleteBallAsync(long id, string line, DateTime leaseUntil, CancellationToken ct);
    Task<List<InningsInsight>> PendingSummariesAsync(DateTime now, int count, CancellationToken ct);
    Task<bool> ClaimSummaryAsync(int id, DateTime now, DateTime leaseUntil, CancellationToken ct);
    Task<bool> CompleteSummaryAsync(int id, string[] highlights, DateTime leaseUntil, CancellationToken ct);
}
