using Microsoft.EntityFrameworkCore;

namespace Krikbuzz.Live.Infrastructure.Repositories;

public class ChatRepository(AppDbContext db) : IChatRepository
{
    public async Task<List<ChatMessageDto>> HistoryAsync(string matchId, long? since, int take, CancellationToken ct)
    {
        var query = from message in db.ChatMessages.AsNoTracking()
                    join user in db.Users.AsNoTracking() on message.UserId equals user.Id
                    where message.MatchId == matchId && message.IsModerated
                    select new { message.Id, message.MatchId, UserName = user.Name, message.Text, message.CreatedAt };
        var page = since is { } cursor
            ? await query.Where(x => x.Id > cursor).OrderBy(x => x.Id).Take(take).ToListAsync(ct)
            : await query.OrderByDescending(x => x.Id).Take(take).ToListAsync(ct);
        if (since is null) page.Reverse();
        return page.Select(x => new ChatMessageDto(x.Id, x.MatchId, x.UserName, x.Text, x.CreatedAt)).ToList();
    }
    public async Task AddAsync(ChatMessage message, CancellationToken ct)
    {
        db.ChatMessages.Add(message);
        await db.SaveChangesAsync(ct);
    }
}
