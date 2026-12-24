namespace Krikbuzz.Live.Application.Interfaces;

public interface IChatRepository
{
    Task AddAsync(ChatMessage message, CancellationToken ct);
    Task<List<ChatMessageDto>> HistoryAsync(string matchId, long? since, int take, CancellationToken ct);
}
