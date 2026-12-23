
namespace Krikbuzz.Live.Application.Services;

public record MatchContext(Match Match, Innings Innings, IReadOnlyList<Ball> Balls, Team Batting, Team Bowling, DateTime? LastBallAt);

public interface IBallService
{
    /// <summary>The only write path for deliveries. The factory may return null to skip.</summary>
    Task<BallDto?> RecordAsync(string matchId, Func<MatchContext, BallInputDto?> factory, CancellationToken ct);
}

public class BallService(IMatchRepository matches, IPredictionRepository predictions, IDistributedLock locks,
    ICommitNotifier notifier, IInsightRepository insights) : IBallService
{
    public async Task<BallDto?> RecordAsync(string matchId, Func<MatchContext, BallInputDto?> factory, CancellationToken ct)
    {
        var dto = await locks.ExecuteAsync<BallDto?>($"match:{matchId}", async () =>
        {
            var match = await matches.GetAsync(matchId, ct) ?? throw AppException.NotFound("Match not found.");
            if (match.Status == MatchStatus.Completed) throw AppException.Conflict("Match is already completed.");
            var innings = (await matches.InningsAsync(matchId, match.CurrentInnings, match.CurrentInnings, ct)).Single();
            var balls = await matches.InningsBallsAsync(innings.Id, ct);
            var batting = (await matches.TeamAsync(innings.BattingTeamId, ct))!;
            var bowling = (await matches.TeamAsync(innings.BowlingTeamId, ct))!;
            var input = factory(new(match, innings, balls, batting, bowling, await matches.LastBallAtAsync(matchId, ct)));
            if (input is null) return null;

            var before = ScoringEngine.Summarize(balls);
            var over = before.LegalBalls / 6 + 1;
            Validate(input, balls, batting, bowling, over);
            var ball = new Ball
            {
                MatchId = matchId, InningsId = innings.Id, Seq = await matches.MaxSeqAsync(matchId, ct) + 1,
                OverNumber = over, BallNumber = before.LegalBalls % 6 + 1,
                Runs = input.Runs, Extras = input.Extras, ExtraType = input.ExtraType,
                IsLegalDelivery = ScoringEngine.IsLegal(input.ExtraType),
                Wicket = input.Wicket, WicketType = input.WicketType,
                DismissedPlayerId = input.Wicket ? input.DismissedPlayerId ?? input.BatsmanId : null,
                BatsmanId = input.BatsmanId, BowlerId = input.BowlerId
            };
            ball.Commentary = FallbackCommentary.For(ball);
            matches.Add(ball);
            match.Status = MatchStatus.Live;

            balls.Add(ball);
            var after = ScoringEngine.Summarize(balls);
            int? target = null;
            if (innings.InningsNumber % 2 == 0)
            {
                var first = (await matches.InningsAsync(matchId, innings.InningsNumber - 1, innings.InningsNumber - 1, ct)).Single();
                target = ScoringEngine.Summarize(await matches.InningsBallsAsync(first.Id, ct)).Runs + 1;
            }
            var inningsOver = after.Wickets >= 10 || after.LegalBalls >= match.OversPerInnings * 6 || after.Runs >= target;
            var overComplete = ball.IsLegalDelivery && after.LegalBalls % 6 == 0;

            if (overComplete || inningsOver)
            {
                var runs = balls.Where(b => b.OverNumber == over).Sum(b => b.Runs + b.Extras);
                await predictions.SettleOverAsync(matchId, innings.InningsNumber, over, PredictionRules.BucketFor(runs), ct);
            }
            if (inningsOver)
            {
                insights.Add(InningsInsightService.Build(innings, batting, bowling, balls));
                await predictions.VoidAfterAsync(matchId, innings.InningsNumber, over, ct);
                if (match.Id == Match.DemoId || innings.InningsNumber == 1)
                {
                    match.CurrentInnings++;
                    matches.Add(new Innings
                    {
                        MatchId = matchId, InningsNumber = match.CurrentInnings,
                        BattingTeamId = innings.BowlingTeamId, BowlingTeamId = innings.BattingTeamId
                    });
                }
                else match.Status = MatchStatus.Completed;
            }
            await matches.SaveAsync(ct);
            return BallDto.From(ball, innings.InningsNumber);
        }, ct);

        // Only committed balls are announced. Neither call blocks on clients or AI.
        if (dto is not null)
        {
            notifier.BallCommitted(matchId);
        }
        return dto;
    }

    private static void Validate(BallInputDto x, IReadOnlyList<Ball> balls, Team batting, Team bowling, int over)
    {
        if (ScoringEngine.Validate(x.ExtraType, x.Runs, x.Extras, x.Wicket, x.WicketType) is { } error)
            throw AppException.BadRequest(error);
        var batters = batting.Players.Select(p => p.Id).ToHashSet();
        if (!batters.Contains(x.BatsmanId) || (x.DismissedPlayerId is { } d && !batters.Contains(d)))
            throw AppException.BadRequest("Batter is not in the batting team.");
        if (!bowling.Players.Any(p => p.Id == x.BowlerId)) throw AppException.BadRequest("Bowler is not in the bowling team.");
        var dismissed = balls.Where(b => b.Wicket).Select(b => b.DismissedPlayerId ?? b.BatsmanId).ToHashSet();
        if (dismissed.Contains(x.BatsmanId) || (x.DismissedPlayerId is { } o && dismissed.Contains(o)))
            throw AppException.BadRequest("That batter is already out.");
        var thisOver = balls.FirstOrDefault(b => b.OverNumber == over);
        if (thisOver is not null && thisOver.BowlerId != x.BowlerId) throw AppException.BadRequest("The bowler cannot change mid-over.");
        if (thisOver is null && balls.LastOrDefault()?.BowlerId == x.BowlerId)
            throw AppException.BadRequest("A bowler cannot bowl consecutive overs.");
    }
}
