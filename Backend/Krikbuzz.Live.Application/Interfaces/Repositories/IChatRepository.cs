namespace Krikbuzz.Live.Application.Interfaces;

public interface IChatRepository { Task AddAsync(ChatMessage message, CancellationToken ct); }
