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
            var innings = (await matches.InningsAsync(matchId, dto.Innings, dto.Innings, ct)).FirstOrDefault();
            if (innings is not null && (await matches.InningsBallsAsync(innings.Id, ct)).Any(b => b.OverNumber >= dto.Over))
                throw AppException.Conflict("That over has already started.");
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
        return rows.Select(r => new LeaderboardEntryDto(
            rows.Count(o => o.Points > r.Points || (o.Points == r.Points && o.Correct > r.Correct)) + 1,
            r.Name, r.Points, r.Correct, r.Total)).ToList();
    }
}
