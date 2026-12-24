using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.RateLimiting;

namespace Krikbuzz.Live.API.Controllers;

[ApiController, Route("api/matches")]
public class MatchesController(IMatchService matches, IBallService balls, InningsInsightService insights) : ControllerBase
{
    [HttpGet]
    public Task<List<MatchResponseDto>> List(CancellationToken ct) => matches.ListAsync(ct);

    [HttpGet("{id}")]
    public Task<ScoreboardDto> Get(string id, CancellationToken ct) => matches.ScoreboardAsync(id, ct);

    [HttpGet("{id}/snapshot")]
    public Task<OfflineScorecardDto> Snapshot(string id, CancellationToken ct) => matches.SnapshotAsync(id, ct);

    [HttpPost("{id}/control"), Authorize(Roles = Roles.Admin)]
    public Task<MatchResponseDto> Control(string id, MatchControlDto dto, CancellationToken ct) => matches.ControlAsync(id, dto, ct);

    [HttpGet("{id}/balls")]
    public Task<BallsResponseDto> Balls(string id, [FromQuery] int since, CancellationToken ct) => matches.BallsAsync(id, since, ct);

    [HttpGet("{id}/innings/{innings:int}/summary")]
    public Task<InningsSummaryDto> Summary(string id, int innings, CancellationToken ct) =>
        insights.GetAsync(id, innings, ct);

    [HttpPost, Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<MatchResponseDto>> Create(CreateMatchRequestDto dto, CancellationToken ct)
    {
        var match = await matches.CreateAsync(dto, ct);
        return CreatedAtAction(nameof(Get), new { id = match.Id }, match);
    }

    [HttpPut("{id}"), Authorize(Roles = Roles.Admin)]
    public Task<MatchResponseDto> Update(string id, UpdateMatchRequestDto dto, CancellationToken ct) => matches.UpdateAsync(id, dto, ct);

    [HttpPost("{id}/balls"), Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<BallDto>> AddBall(string id, BallInputDto dto, CancellationToken ct) =>
        StatusCode(201, await balls.RecordAsync(id, _ => dto, ct));

    [HttpPost("{id}/simulate"), Authorize(Roles = Roles.Admin)]
    public async Task<BallsResponseDto> Simulate(string id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] SimulateRequestDto? dto, CancellationToken ct)
    {
        await matches.EnsureExistsAsync(id, ct);
        var created = new List<BallDto>();
        for (var i = 0; i < (dto?.Count ?? 1); i++)
        {
            try { created.Add((await balls.RecordAsync(id, c => BallGenerator.Next(c, Random.Shared), ct))!); }
            catch (AppException e) when (e.Status == 409 && created.Count > 0) { break; } // match finished
        }
        return new(created);
    }
}

[ApiController, Route("api/teams")]
public class TeamsController(IMatchService matches) : ControllerBase
{
    [HttpGet]
    public Task<List<TeamDto>> List(CancellationToken ct) => matches.TeamsAsync(ct);

    [HttpPost, Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<TeamDto>> Create(CreateTeamRequestDto dto, CancellationToken ct) =>
        StatusCode(201, await matches.CreateTeamAsync(dto, ct));
}

[ApiController, Route("api/matches/{id}")]
public class EngagementController(IPredictionService predictions, IChatService chat, IAskMatchService ask) : ControllerBase
{
    [HttpPost("predictions"), Authorize(Roles = Roles.Fan)]
    public async Task<ActionResult<PredictionResponseDto>> Predict(string id, PredictionRequestDto dto, CancellationToken ct) =>
        StatusCode(201, await predictions.SubmitAsync(id, User.UserId(), dto, ct));

    [HttpGet("leaderboard")]
    public Task<List<LeaderboardEntryDto>> Leaderboard(string id, CancellationToken ct) => predictions.LeaderboardAsync(id, ct);

    [HttpGet("chat"), Authorize]
    public Task<List<ChatMessageDto>> ChatHistory(string id, [FromQuery] long? since, CancellationToken ct, [FromQuery] int take = 50)
        => chat.HistoryAsync(id, since, take, ct);

    [HttpPost("chat"), Authorize]
    public async Task<ActionResult<ChatMessageDto>> Chat(string id, ChatRequestDto dto, CancellationToken ct) =>
        StatusCode(201, await chat.SendAsync(id, User.UserId(), dto.Text, ct));

    [HttpPost("ask"), EnableRateLimiting("ask")]
    public Task<AskResponseDto> Ask(string id, AskRequestDto dto, CancellationToken ct) => ask.AskAsync(id, dto.Question, ct);
}
