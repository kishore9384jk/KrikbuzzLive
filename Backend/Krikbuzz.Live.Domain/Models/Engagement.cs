namespace Krikbuzz.Live.Domain.Models;

public class Prediction
{
    public long Id { get; set; }
    public string MatchId { get; set; } = "";
    public Guid UserId { get; set; }
    public int Innings { get; set; }
    public int Over { get; set; }
    public string Bucket { get; set; } = "";
    public int Points { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsScored { get; set; }
    /// <summary>True when the innings ended before the over was bowled.</summary>
    public bool IsVoid { get; set; }
}

public class ChatMessage
{
    public long Id { get; set; }
    public string MatchId { get; set; } = "";
    public Guid UserId { get; set; }
    public string Text { get; set; } = "";
    /// <summary>True once the message has passed moderation.</summary>
    public bool IsModerated { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>Counts attempts (including blocked messages) independently of persisted accepted chat.</summary>
public sealed class ChatRateAttempt
{
    public long Id { get; set; }
    public Guid UserId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class InningsInsight
{
    public int Id { get; set; }
    public int InningsId { get; set; }
    public string MatchId { get; set; } = "";
    public int InningsNumber { get; set; }
    public string Highlight1 { get; set; } = "";
    public string Highlight2 { get; set; } = "";
    public string Highlight3 { get; set; } = "";
    public bool AiGenerated { get; set; }
    public DateTime NextAttemptAt { get; set; } = DateTime.UtcNow;
}
