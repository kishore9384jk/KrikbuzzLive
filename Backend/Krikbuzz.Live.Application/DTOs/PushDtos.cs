using System.ComponentModel.DataAnnotations;
namespace Krikbuzz.Live.Application.DTOs;
public sealed class PushKeysDto
{
    [Required, StringLength(200)] public string P256dh { get; set; } = "";
    [Required, StringLength(100)] public string Auth { get; set; } = "";
}
public sealed class PushSubscribeDto
{
    [Required, StringLength(2048)] public string Endpoint { get; set; } = "";
    [Required] public PushKeysDto Keys { get; set; } = new();
}
public record PushSubscriptionDto(Guid Id, string MatchId, DateTime CreatedAt);
public record PushConfigurationDto(bool Enabled, string? PublicKey);
public record WicketNotification(string Type, string Title, string Body, string MatchId, int Seq, string Url, string Tag);
