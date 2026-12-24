using System.ComponentModel.DataAnnotations;

namespace Krikbuzz.Live.Application.DTOs;

public record BallDto(string Type, int Seq, string MatchId, int Innings, int Over, int Ball, int Runs, int Extras,
    ExtraType ExtraType, bool IsLegalDelivery, bool Wicket, WicketType? WicketType, int BatsmanId, int BowlerId,
    int? DismissedPlayerId, string? Commentary, DateTime CreatedAt)
{
    public static BallDto From(Ball b, int innings) => new("ball", b.Seq, b.MatchId, innings, b.OverNumber, b.BallNumber,
        b.Runs, b.Extras, b.ExtraType, b.IsLegalDelivery, b.Wicket, b.WicketType, b.BatsmanId, b.BowlerId,
        b.DismissedPlayerId, b.Commentary, b.CreatedAt);
}
public record BallsResponseDto(IReadOnlyList<BallDto> Balls);
public record MatchResponseDto(string Id, string Name, MatchStatus Status, int CurrentInnings, int TeamAId, int TeamBId,
    int OversPerInnings, DateTime StartTime, bool AutoSimulate = false)
{
    public static MatchResponseDto From(Match m) =>
        new(m.Id, m.Name, m.Status, m.CurrentInnings, m.TeamAId, m.TeamBId, m.OversPerInnings, m.StartTime, m.Id == Match.DemoId || m.AutoSimulate);
}
public record ExtrasDto(int Wides, int NoBalls, int Byes, int LegByes, int Total);
public record BattingDto(int PlayerId, string Name, int Runs, int Balls, int Fours, int Sixes, bool IsOut, string? Dismissal);
public record BowlingDto(int PlayerId, string Name, string Overs, int Maidens, int Runs, int Wickets, int Wides, int NoBalls, decimal Economy);
public record InningsDto(int InningsNumber, string BattingTeam, int Runs, int Wickets, string Overs, int LegalBalls,
    decimal RunRate, int? Target, ExtrasDto Extras, IReadOnlyList<BallDto> CurrentOver,
    IReadOnlyList<BattingDto> Batting, IReadOnlyList<BowlingDto> Bowling);
public record ScoreboardDto(MatchResponseDto Match, IReadOnlyList<InningsDto> Innings);

public class CreateMatchRequestDto
{
    [Required, StringLength(120, MinimumLength = 3)] public string Name { get; set; } = "";
    [Range(1, int.MaxValue)] public int TeamAId { get; set; }
    [Range(1, int.MaxValue)] public int TeamBId { get; set; }
    [Range(1, 50)] public int OversPerInnings { get; set; } = 20;
    public DateTime StartTime { get; set; }
    public bool AutoSimulate { get; set; }
}
public class UpdateMatchRequestDto
{
    [Required, StringLength(120, MinimumLength = 3)] public string Name { get; set; } = "";
    [EnumDataType(typeof(MatchStatus))] public MatchStatus Status { get; set; }
    public DateTime StartTime { get; set; }
}
public class CreateTeamRequestDto
{
    [Required, StringLength(80, MinimumLength = 2)] public string Name { get; set; } = "";
    [Required, StringLength(6, MinimumLength = 2)] public string ShortName { get; set; } = "";
    [Required, StringLength(60, MinimumLength = 2)] public string Country { get; set; } = "";
    /// <summary>Exactly 11 names in batting order; the last five bowl in simulations.</summary>
    [Required, MinLength(11), MaxLength(11)] public List<string> Players { get; set; } = [];
}
public record PlayerDto(int Id, string Name, string Role);
public record TeamDto(int Id, string Name, string ShortName, string Country, IReadOnlyList<PlayerDto> Players)
{
    public static TeamDto From(Team t) => new(t.Id, t.Name, t.ShortName, t.Country,
        t.Players.OrderBy(p => p.BattingOrder).Select(p => new PlayerDto(p.Id, p.Name, p.Role)).ToList());
}
public class BallInputDto
{
    [Range(0, 6)] public int Runs { get; set; }
    [Range(0, 7)] public int Extras { get; set; }
    public ExtraType ExtraType { get; set; }
    public bool Wicket { get; set; }
    public WicketType? WicketType { get; set; }
    public int? DismissedPlayerId { get; set; }
    [Range(1, int.MaxValue)] public int BatsmanId { get; set; }
    [Range(1, int.MaxValue)] public int BowlerId { get; set; }
    [MaxLength(300)] public string? Commentary { get; set; }
}
public class SimulateRequestDto { [Range(1, 30)] public int Count { get; set; } = 1; }

public class MatchControlDto
{
    [Required, RegularExpression("^(start|pause|resume)$")]
    public string Action { get; set; } = "";
}
public record OfflineScorecardDto(string MatchId, int LastSeq, DateTime SavedAt, ScoreboardDto Scoreboard);
public record AdminOverviewDto(int Teams, int Players, int Fans, int Admins, int Scheduled, int Live, int Completed,
    long Balls, long Predictions, long ChatMessages, long PendingCommentary, long CompletedCommentary, long PushSubscriptions);
