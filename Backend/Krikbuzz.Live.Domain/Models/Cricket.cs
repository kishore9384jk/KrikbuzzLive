namespace Krikbuzz.Live.Domain.Models;

public class Team
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string ShortName { get; set; } = "";
    public string Country { get; set; } = "";
    public List<Player> Players { get; set; } = [];
}

public class Player
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int TeamId { get; set; }
    public string Role { get; set; } = "";
    public int BattingOrder { get; set; }
}

public class Match
{
    public const string DemoId = "demo";
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    public MatchStatus Status { get; set; }
    public int CurrentInnings { get; set; } = 1;
    public int TeamAId { get; set; }
    public int TeamBId { get; set; }
    public int OversPerInnings { get; set; } = 20;
    public bool AutoSimulate { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Innings
{
    public int Id { get; set; }
    public string MatchId { get; set; } = "";
    /// <summary>Increases forever for the demo match; odd numbers bat first, even numbers chase.</summary>
    public int InningsNumber { get; set; }
    public int BattingTeamId { get; set; }
    public int BowlingTeamId { get; set; }
}

public class Ball : IBallFacts
{
    public long Id { get; set; }
    public string MatchId { get; set; } = "";
    public int InningsId { get; set; }
    public int Seq { get; set; }
    public int OverNumber { get; set; }
    public int BallNumber { get; set; }
    public int Runs { get; set; }
    public int Extras { get; set; }
    public ExtraType ExtraType { get; set; }
    public bool IsLegalDelivery { get; set; }
    public bool Wicket { get; set; }
    public WicketType? WicketType { get; set; }
    public int BatsmanId { get; set; }
    public int BowlerId { get; set; }
    public int? DismissedPlayerId { get; set; }
    public string? Commentary { get; set; }
    public bool AiCommentaryGenerated { get; set; }
    public DateTime CommentaryNextAttemptAt { get; set; } = DateTime.UtcNow;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
