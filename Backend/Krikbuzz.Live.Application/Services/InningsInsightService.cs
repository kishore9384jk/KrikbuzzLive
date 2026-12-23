namespace Krikbuzz.Live.Application.Services;

public record InningsSummaryDto(int Innings, string[] Highlights, bool AiGenerated);

public sealed class InningsInsightService(IInsightRepository insights, IMatchService matches)
{
    public async Task<InningsSummaryDto> GetAsync(string matchId, int innings, CancellationToken ct)
    {
        await matches.EnsureExistsAsync(matchId, ct);
        var summary = await insights.SummaryAsync(matchId, innings, ct)
            ?? throw AppException.NotFound("Innings summary is available after the innings ends.");
        return new(summary.InningsNumber, [summary.Highlight1, summary.Highlight2, summary.Highlight3], summary.AiGenerated);
    }

    public static InningsInsight Build(Innings innings, Team batting, Team bowling, IReadOnlyList<Ball> balls)
    {
        var score = ScoringEngine.Summarize(balls);
        var top = ScoringEngine.Batting(balls).OrderByDescending(x => x.Runs).ThenBy(x => x.PlayerId).First();
        var best = ScoringEngine.Bowling(balls).OrderByDescending(x => x.Wickets).ThenBy(x => x.RunsConceded).ThenBy(x => x.PlayerId).First();
        return new()
        {
            InningsId = innings.Id, MatchId = innings.MatchId, InningsNumber = innings.InningsNumber,
            Highlight1 = $"{batting.Name} finished on {score.Runs}/{score.Wickets} in {score.Overs} overs.",
            Highlight2 = $"{batting.Players.Single(x => x.Id == top.PlayerId).Name} scored {top.Runs} runs.",
            Highlight3 = $"{bowling.Players.Single(x => x.Id == best.PlayerId).Name} took {best.Wickets} wickets for {best.RunsConceded} runs."
        };
    }
}
