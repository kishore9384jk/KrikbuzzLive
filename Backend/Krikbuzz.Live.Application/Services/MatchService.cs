namespace Krikbuzz.Live.Application.Services;

public interface IMatchService
{
    Task<List<MatchResponseDto>> ListAsync(CancellationToken ct);
    Task<ScoreboardDto> ScoreboardAsync(string id, CancellationToken ct);
    Task<BallsResponseDto> BallsAsync(string id, int since, CancellationToken ct);
    Task EnsureExistsAsync(string id, CancellationToken ct);
    Task<MatchResponseDto> CreateAsync(CreateMatchRequestDto dto, CancellationToken ct);
    Task<MatchResponseDto> UpdateAsync(string id, UpdateMatchRequestDto dto, CancellationToken ct);
    Task<List<TeamDto>> TeamsAsync(CancellationToken ct);
    Task<TeamDto> CreateTeamAsync(CreateTeamRequestDto dto, CancellationToken ct);
}

public class MatchService(IMatchRepository matches) : IMatchService
{
    public async Task<List<MatchResponseDto>> ListAsync(CancellationToken ct) =>
        (await matches.ListAsync(ct)).Select(MatchResponseDto.From).ToList();

    private async Task<Match> RequireAsync(string id, CancellationToken ct) =>
        await matches.GetAsync(id, ct) ?? throw AppException.NotFound("Match not found.");

    public async Task EnsureExistsAsync(string id, CancellationToken ct) => await RequireAsync(id, ct);

    /// <summary>Shows the current pair of innings (the demo match has many cycles).</summary>
    public async Task<ScoreboardDto> ScoreboardAsync(string id, CancellationToken ct)
    {
        var match = await RequireAsync(id, ct);
        var from = match.CurrentInnings % 2 == 0 ? match.CurrentInnings - 1 : match.CurrentInnings;
        var result = new List<InningsDto>();
        int? target = null;
        foreach (var innings in await matches.InningsAsync(id, from, from + 1, ct))
        {
            var balls = await matches.InningsBallsAsync(innings.Id, ct);
            var team = (await matches.TeamAsync(innings.BattingTeamId, ct))!;
            var names = team.Players.Concat((await matches.TeamAsync(innings.BowlingTeamId, ct))!.Players).ToDictionary(p => p.Id, p => p.Name);
            var s = ScoringEngine.Summarize(balls);
            var over = balls.LastOrDefault()?.OverNumber;
            result.Add(new(innings.InningsNumber, team.Name, s.Runs, s.Wickets, s.Overs, s.LegalBalls, s.RunRate, target,
                new(s.Wides, s.NoBalls, s.Byes, s.LegByes, s.ExtrasTotal),
                balls.Where(b => b.OverNumber == over).Select(b => BallDto.From(b, innings.InningsNumber)).ToList(),
                ScoringEngine.Batting(balls).Select(l => new BattingDto(l.PlayerId, names[l.PlayerId], l.Runs, l.Balls, l.Fours, l.Sixes, l.IsOut, l.Dismissal)).ToList(),
                ScoringEngine.Bowling(balls).Select(l => new BowlingDto(l.PlayerId, names[l.PlayerId], l.Overs, l.Maidens, l.RunsConceded, l.Wickets, l.Wides, l.NoBalls, l.Economy)).ToList()));
            target = s.Runs + 1;
        }
        return new(MatchResponseDto.From(match), result);
    }

    public async Task<BallsResponseDto> BallsAsync(string id, int since, CancellationToken ct)
    {
        await RequireAsync(id, ct);
        if (since < 0) throw AppException.BadRequest("since cannot be negative.");
        return new(await matches.BallsSinceAsync(id, since, int.MaxValue, ct));
    }

    public async Task<MatchResponseDto> CreateAsync(CreateMatchRequestDto dto, CancellationToken ct)
    {
        if (dto.TeamAId == dto.TeamBId) throw AppException.BadRequest("Teams must be different.");
        if (await matches.TeamAsync(dto.TeamAId, ct) is null || await matches.TeamAsync(dto.TeamBId, ct) is null)
            throw AppException.BadRequest("Unknown team.");
        var match = new Match
        {
            Name = dto.Name.Trim(), TeamAId = dto.TeamAId, TeamBId = dto.TeamBId,
            OversPerInnings = dto.OversPerInnings, StartTime = dto.StartTime.ToUniversalTime()
        };
        matches.Add(match);
        matches.Add(new Innings { MatchId = match.Id, InningsNumber = 1, BattingTeamId = dto.TeamAId, BowlingTeamId = dto.TeamBId });
        await matches.SaveAsync(ct);
        return MatchResponseDto.From(match);
    }

    public async Task<MatchResponseDto> UpdateAsync(string id, UpdateMatchRequestDto dto, CancellationToken ct)
    {
        var match = await RequireAsync(id, ct);
        if (match.Id == Match.DemoId && dto.Status != MatchStatus.Live) throw AppException.Conflict("The demo match must stay live.");
        (match.Name, match.Status, match.StartTime) = (dto.Name.Trim(), dto.Status, dto.StartTime.ToUniversalTime());
        await matches.SaveAsync(ct);
        return MatchResponseDto.From(match);
    }

    public async Task<List<TeamDto>> TeamsAsync(CancellationToken ct) => (await matches.TeamsAsync(ct)).Select(TeamDto.From).ToList();

    public async Task<TeamDto> CreateTeamAsync(CreateTeamRequestDto dto, CancellationToken ct)
    {
        if (dto.Players.Any(p => string.IsNullOrWhiteSpace(p) || p.Length > 80))
            throw AppException.BadRequest("Player names must be 1-80 characters.");
        var team = new Team
        {
            Name = dto.Name.Trim(), ShortName = dto.ShortName.Trim().ToUpperInvariant(), Country = dto.Country.Trim(),
            Players = dto.Players.Select((n, i) => new Player { Name = n.Trim(), BattingOrder = i + 1, Role = i < 6 ? "Batter" : "Bowler" }).ToList()
        };
        matches.Add(team);
        await matches.SaveAsync(ct);
        return TeamDto.From(team);
    }
}
