using Microsoft.Extensions.Logging;

namespace Krikbuzz.Live.Application.Services;

public interface IChatService
{
    Task<ChatMessageDto> SendAsync(string matchId, Guid userId, string text, CancellationToken ct);
    Task<List<ChatMessageDto>> HistoryAsync(string matchId, long? since, int take, CancellationToken ct);
}

public class ChatService(IMatchRepository matches, IUserRepository users, IChatRepository chat,
    IChatModerationService moderation, IRealtimeService realtime, IChatRateLimiter limiter, ILogger<ChatService> log) : IChatService
{
    public async Task<List<ChatMessageDto>> HistoryAsync(string matchId, long? since, int take, CancellationToken ct)
    {
        if (await matches.GetAsync(matchId, ct) is null) throw AppException.NotFound("Match not found.");
        if (since < 0 || take is < 1 or > 100) throw AppException.BadRequest("Invalid chat cursor or page size.");
        return await chat.HistoryAsync(matchId, since, take, ct);
    }
    public async Task<ChatMessageDto> SendAsync(string matchId, Guid userId, string text, CancellationToken ct)
    {
        if (await matches.GetAsync(matchId, ct) is null) throw AppException.NotFound("Match not found.");
        if (!await limiter.TryAcquireAsync(userId, ct)) throw new AppException(429, "At most 5 messages per 10 seconds.");
        var clean = new string(text.Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (clean.Length is 0 or > 300) throw AppException.BadRequest("Message must be 1-300 characters.");
        var user = await users.FindByIdAsync(userId, ct) ?? throw AppException.Unauthorized("Unknown user.");

        switch (await moderation.CheckAsync(clean, ct))
        {
            case ModerationResult.Blocked: throw new AppException(422, "Message was blocked by moderation.");
            case ModerationResult.Unavailable: throw new AppException(503, "Moderation is unavailable. Try again shortly.");
        }
        var message = new ChatMessage { MatchId = matchId, UserId = userId, Text = clean, IsModerated = true };
        await chat.AddAsync(message, ct);
        var dto = new ChatMessageDto(message.Id, matchId, user.Name, clean, message.CreatedAt);
        try { await realtime.PublishChatAsync(dto, ct); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Do not report a committed, moderated message as unsent merely because a
            // best-effort realtime transport is temporarily unavailable.
            log.LogWarning(ex, "Chat realtime publication failed for persisted message {MessageId}", dto.Id);
        }
        return dto;
    }
}
