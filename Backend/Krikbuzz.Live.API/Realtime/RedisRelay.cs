using System.Text.Json;
using StackExchange.Redis;

namespace Krikbuzz.Live.API.Realtime;

/// <summary>
/// Redis carries wake-up hints and raw-socket commentary updates between API instances.
/// Ball data always comes from the ordered SQL cursor, even during transient Redis failures.
/// SignalR has its own Redis backplane for chat and authenticated hub events.
/// </summary>
public sealed class RedisRelay(IServiceProvider services, MatchSignal signal, ILogger<RedisRelay> logger)
    : BackgroundService, ICommitNotifier
{
    private static readonly RedisChannel BallChannel = RedisChannel.Literal("krikbuzz:ball-wake:v1");
    private static readonly RedisChannel CommentaryChannel = RedisChannel.Literal("krikbuzz:commentary:v1");
    private readonly string instance = Guid.NewGuid().ToString("N");
    private ISubscriber? subscriber;
    private record Envelope(string Source, CommentaryUpdate Update);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public void BallCommitted(string matchId)
    {
        signal.Pulse(matchId);
        // Notification is noncritical. Polling fills gaps when Redis disconnects.
        _ = PublishSafeAsync(BallChannel, matchId);
    }

    public Task SendCommentaryAsync(CommentaryUpdate update) =>
        PublishSafeAsync(CommentaryChannel, JsonSerializer.Serialize(new Envelope(instance, update), Json));

    private async Task PublishSafeAsync(RedisChannel channel, RedisValue value)
    {
        var bus = subscriber;
        if (bus is null) return;
        try { await bus.PublishAsync(channel, value).ConfigureAwait(false); }
        catch (Exception ex) { logger.LogWarning(ex, "Redis hint publication failed; SQL replay remains available."); }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var connection = services.GetService<IConnectionMultiplexer>();
        if (connection is null) return;
        var sub = connection.GetSubscriber();
        try
        {
            await sub.SubscribeAsync(BallChannel, (_, value) => signal.Pulse(value.ToString()));
            await sub.SubscribeAsync(CommentaryChannel, (_, value) =>
            {
                try
                {
                    var envelope = JsonSerializer.Deserialize<Envelope>(value.ToString(), Json);
                    if (envelope is not null && envelope.Source != instance)
                        services.GetRequiredService<RealtimeService>().DispatchLocal(envelope.Update);
                }
                catch (JsonException) { logger.LogWarning("Invalid commentary hint ignored."); }
            });
            subscriber = sub;
            await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
        catch (Exception ex) { logger.LogError(ex, "Redis relay unavailable. Ball SQL polling continues; cross-instance raw commentary is degraded."); }
        finally
        {
            subscriber = null;
            try
            {
                await sub.UnsubscribeAsync(BallChannel).ConfigureAwait(false);
                await sub.UnsubscribeAsync(CommentaryChannel).ConfigureAwait(false);
            }
            catch (Exception ex) { logger.LogWarning(ex, "Redis relay unsubscribe failed."); }
        }
    }
}
