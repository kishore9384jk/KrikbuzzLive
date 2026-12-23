using System.Net.WebSockets;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Krikbuzz.Live.API.Hubs;

/// <summary>Plain JSON WebSocket: /ws?matchId=demo&amp;since=0</summary>
public static class RawWebSocketEndpoint
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public static async Task HandleAsync(HttpContext context, IMatchService matches, BallFeed feed,
        RealtimeService realtime, IHostApplicationLifetime lifetime)
    {
        if (!context.WebSockets.IsWebSocketRequest) throw AppException.BadRequest("WebSocket request expected.");
        var matchId = context.Request.Query["matchId"].ToString();
        var sinceText = context.Request.Query["since"].ToString();
        var since = 0;
        if (sinceText.Length > 0 && (!int.TryParse(sinceText, out since) || since < 0))
            throw AppException.BadRequest("since must be a non-negative integer.");
        await matches.EnsureExistsAsync(matchId, context.RequestAborted);

        var (updates, subscription) = realtime.Subscribe(matchId);
        using var _ = subscription;
        using var socket = await context.WebSockets.AcceptWebSocketAsync();
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, lifetime.ApplicationStopping);
        using var sendGate = new SemaphoreSlim(1, 1);

        async Task SendAsync<T>(T message)
        {
            await sendGate.WaitAsync(cts.Token);
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cts.Token);
                timeout.CancelAfter(TimeSpan.FromSeconds(5)); // drop clients that stop reading
                await socket.SendAsync(JsonSerializer.SerializeToUtf8Bytes(message, Json), WebSocketMessageType.Text, true, timeout.Token);
            }
            finally { sendGate.Release(); }
        }
        async Task SendBallsAsync()
        {
            await foreach (var ball in feed.ReadAsync(matchId, since, cts.Token)) await SendAsync(ball);
        }
        async Task SendCommentaryAsync()
        {
            await foreach (var update in updates.ReadAllAsync(cts.Token)) await SendAsync(update);
        }
        async Task ReceiveUntilCloseAsync()
        {
            var buffer = new byte[1024]; // client messages are ignored
            while ((await socket.ReceiveAsync(buffer.AsMemory(), cts.Token)).MessageType != WebSocketMessageType.Close) { }
        }

        Task[] tasks = [SendBallsAsync(), SendCommentaryAsync(), ReceiveUntilCloseAsync()];
        await Task.WhenAny(tasks);
        await cts.CancelAsync();
        try { await Task.WhenAll(tasks); }
        catch (Exception ex) when (ex is OperationCanceledException or WebSocketException or InvalidOperationException or System.Threading.Channels.ChannelClosedException) { }
        socket.Abort();
    }
}
