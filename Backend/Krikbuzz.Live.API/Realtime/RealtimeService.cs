using System.Collections.Concurrent;
using System.Threading.Channels;
using Microsoft.AspNetCore.SignalR;

namespace Krikbuzz.Live.API.Realtime;

public class RealtimeService(IHubContext<MatchHub> matchHub, IHubContext<ChatHub> chatHub, RedisRelay relay) : IRealtimeService
{
    private readonly ConcurrentDictionary<Channel<CommentaryUpdate>, string> _sockets = new();

    public void DispatchLocal(CommentaryUpdate update)
    {
        foreach (var (channel, matchId) in _sockets)
            if (matchId == update.MatchId) channel.Writer.TryWrite(update);
    }

    public async Task PublishCommentaryAsync(CommentaryUpdate update, CancellationToken ct)
    {
        DispatchLocal(update);
        await Task.WhenAll(
            relay.SendCommentaryAsync(update),
            matchHub.Clients.Group(MatchHub.Group(update.MatchId)).SendAsync("commentary", update, ct));
    }

    public Task PublishChatAsync(ChatMessageDto message, CancellationToken ct) =>
        chatHub.Clients.Group(MatchHub.Group(message.MatchId)).SendAsync("chat", message, ct);

    public (ChannelReader<CommentaryUpdate> Reader, IDisposable Subscription) Subscribe(string matchId)
    {
        var channel = Channel.CreateBounded<CommentaryUpdate>(new BoundedChannelOptions(50) { FullMode = BoundedChannelFullMode.DropOldest });
        _sockets[channel] = matchId;
        return (channel.Reader, new Unsubscribe(() => { _sockets.TryRemove(channel, out _); channel.Writer.TryComplete(); }));
    }

    private sealed class Unsubscribe(Action action) : IDisposable { public void Dispose() => action(); }
}
