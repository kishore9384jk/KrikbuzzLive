namespace Krikbuzz.Live.Application.Interfaces;

public interface IPredictionRepository
{
    Task<bool> ExistsAsync(Guid userId, string matchId, int innings, int over, CancellationToken ct);
    void Add(Prediction prediction);
    Task SaveAsync(CancellationToken ct);
    Task SettleOverAsync(string matchId, int innings, int over, string actualBucket, CancellationToken ct);
    Task VoidAfterAsync(string matchId, int innings, int over, CancellationToken ct);
    Task<List<LeaderboardRow>> TotalsAsync(string matchId, CancellationToken ct);
}
