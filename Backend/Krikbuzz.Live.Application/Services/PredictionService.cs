namespace Krikbuzz.Live.Application.Services;

public interface IPredictionService
{
    Task<PredictionResponseDto> SubmitAsync(string matchId, Guid userId, PredictionRequestDto dto, CancellationToken ct);
    Task<List<LeaderboardEntryDto>> LeaderboardAsync(string matchId, CancellationToken ct);
}

public class PredictionService(IPredictionRepository predictions, IMatchRepository matches, IDistributedLock locks) : IPredictionService
{
    // Shares the match lock with ball recording, so an over cannot start between the check and the insert.
    public Task<PredictionResponseDto> SubmitAsync(string matchId, Guid userId, PredictionRequestDto dto, CancellationToken ct) =>
        locks.ExecuteAsync($"match:{matchId}", async () =>
        {
            var match = await matches.GetAsync(matchId, ct) ?? throw AppException.NotFound("Match not found.");
            var lastInnings = match.Id == Match.DemoId ? match.CurrentInnings + 1 : 2;
            if (match.Status == MatchStatus.Completed || dto.Innings < match.CurrentInnings || dto.Innings > lastInnings
                || dto.Over > match.OversPerInnings)
                throw AppException.Conflict("Predictions are not open for that over.");
            var current = (await matches.InningsAsync(matchId, match.CurrentInnings, match.CurrentInnings, ct)).Single();
            var currentBalls = await matches.InningsBallsAsync(current.Id, ct);
            var nextOver = (currentBalls.LastOrDefault()?.OverNumber ?? 0) + 1;
            var nextInnings = match.CurrentInnings;
            if (nextOver > match.OversPerInnings)
            {
                nextInnings++;
                nextOver = 1;
            }
            if (nextInnings > lastInnings || dto.Innings != nextInnings || dto.Over != nextOver)
                throw AppException.Conflict("Only the next unstarted over is open for predictions.");
            if (await predictions.ExistsAsync(userId, matchId, dto.Innings, dto.Over, ct))
                throw AppException.Conflict("You already predicted that over.");
            var p = new Prediction { MatchId = matchId, UserId = userId, Innings = dto.Innings, Over = dto.Over, Bucket = dto.Bucket };
            predictions.Add(p);
            await predictions.SaveAsync(ct);
            return new PredictionResponseDto(p.Id, matchId, p.Innings, p.Over, p.Bucket, p.Points, p.IsScored);
        }, ct);

    public async Task<List<LeaderboardEntryDto>> LeaderboardAsync(string matchId, CancellationToken ct)
    {
        if (await matches.GetAsync(matchId, ct) is null) throw AppException.NotFound("Match not found.");
        var rows = (await predictions.TotalsAsync(matchId, ct))
            .OrderByDescending(r => r.Points).ThenByDescending(r => r.Correct).ThenBy(r => r.Name).ToList();
        // Ties share a rank (1, 1, 3).
        var result = new List<LeaderboardEntryDto>(rows.Count);
        var rank = 0;
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            if (i == 0 || rows[i-1].Points != r.Points || rows[i-1].Correct != r.Correct) rank = i + 1;
            result.Add(new(rank, r.Name, r.Points, r.Correct, r.Total));
        }
        return result;
    }
}
