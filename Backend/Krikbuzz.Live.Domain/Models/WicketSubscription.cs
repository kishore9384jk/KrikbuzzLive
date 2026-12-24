namespace Krikbuzz.Live.Domain.Models;

/// <summary>Private browser Push API subscription. LastSeq is an at-least-once delivery cursor.</summary>
public sealed class WicketSubscription
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string MatchId { get; set; } = "";
    public string EndpointHash { get; set; } = "";
    public string Endpoint { get; set; } = "";
    public string P256dh { get; set; } = "";
    public string Auth { get; set; } = "";
    public int LastSeq { get; set; }
    public DateTime NextAttemptAt { get; set; } = DateTime.UtcNow;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
