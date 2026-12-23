
namespace Krikbuzz.Live.Infrastructure.Repositories;

public class ChatRepository(AppDbContext db) : IChatRepository
{
    public async Task AddAsync(ChatMessage message, CancellationToken ct)
    {
        db.ChatMessages.Add(message);
        await db.SaveChangesAsync(ct);
    }
}
