namespace Krikbuzz.Live.Application.Interfaces;

public record CommentaryUpdate(string Type, string MatchId, int BallSeq, string Commentary);

public interface IRealtimeService
{
    Task PublishCommentaryAsync(CommentaryUpdate update, CancellationToken ct);
    Task PublishChatAsync(ChatMessageDto message, CancellationToken ct);
}

