using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace Krikbuzz.Live.Infrastructure.Realtime;

/// <summary>
/// One database tailer per active match per process, not per socket.
/// A subscriber is registered before replay starts. Replay reads committed rows to the current
/// tail, then queued live rows are drained in sequence; duplicates are skipped. A slow reader
/// is disconnected rather than allowed to block other fans.
/// </summary>
public sealed class BallFeed(IServiceScopeFactory scopes, MatchSignal signal, ILogger<BallFeed> log)
{
    private const int Batch = 200;
    private readonly object gate = new();
    private readonly Dictionary<string, Pump> pumps = new(StringComparer.Ordinal);

    private sealed class Pump
    {
        public readonly CancellationTokenSource Stop = new();
        public readonly TaskCompletionSource Ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public readonly HashSet<Channel<BallDto>> Subscribers = new();
    }

    private (Pump Pump, Channel<BallDto> Channel) Subscribe(string matchId)
    {
        lock (gate)
        {
            var channel = Channel.CreateBounded<BallDto>(new BoundedChannelOptions(512)
            {
                SingleReader = true, SingleWriter = false,
                FullMode = BoundedChannelFullMode.Wait, AllowSynchronousContinuations = false
            });
            if (!pumps.TryGetValue(matchId, out var pump))
            {
                pump = new Pump();
                pumps.Add(matchId, pump);
                pump.Subscribers.Add(channel);
                var captured = pump;
                _ = Task.Run(() => TailAsync(matchId, captured));
            }
            else pump.Subscribers.Add(channel);
            return (pump, channel);
        }
    }

    private void Unsubscribe(string matchId, Pump pump, Channel<BallDto> channel)
    {
        lock (gate)
        {
            pump.Subscribers.Remove(channel);
            channel.Writer.TryComplete();
            if (pump.Subscribers.Count == 0 && pumps.TryGetValue(matchId, out var active) && ReferenceEquals(active, pump))
            {
                pumps.Remove(matchId);
                pump.Stop.Cancel();
                signal.Pulse(matchId);
            }
        }
    }

    private async Task TailAsync(string matchId, Pump pump)
    {
        var ct = pump.Stop.Token;
        try
        {
            int cursor;
            await using (var scope = scopes.CreateAsyncScope())
                cursor = await scope.ServiceProvider.GetRequiredService<IMatchRepository>().MaxSeqAsync(matchId, ct);
            // Registration happens before this watermark, so all pre-watermark deliveries
            // are replayable from the database and all later ones are tailed.
            pump.Ready.TrySetResult();
            while (!ct.IsCancellationRequested)
            {
                var wake = signal.Next(matchId);
                List<BallDto> batch;
                await using (var scope = scopes.CreateAsyncScope())
                    batch = await scope.ServiceProvider.GetRequiredService<IMatchRepository>().BallsSinceAsync(matchId, cursor, Batch, ct);
                if (batch.Count > 0)
                {
                    lock (gate)
                    {
                        foreach (var ball in batch)
                        {
                            cursor = ball.Seq;
                            foreach (var subscriber in pump.Subscribers.ToArray())
                                if (!subscriber.Writer.TryWrite(ball))
                                {
                                    // Channel contains only an ordered prefix. Upon drain, the socket
                                    // terminates and resumes from its confirmed sequence on reconnect.
                                    subscriber.Writer.TryComplete(new InvalidOperationException("Slow subscriber; reconnect to replay."));
                                    pump.Subscribers.Remove(subscriber);
                                }
                        }
                        if (pump.Subscribers.Count == 0)
                        {
                            if (pumps.TryGetValue(matchId, out var active) && ReferenceEquals(active, pump)) pumps.Remove(matchId);
                            pump.Stop.Cancel();
                        }
                    }
                }
                if (batch.Count == Batch) continue;
                await Task.WhenAny(wake, Task.Delay(250, ct));
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { pump.Ready.TrySetCanceled(ct); }
        catch (Exception ex)
        {
            log.LogWarning(ex, "Match tailer failed for {MatchId}; clients can reconnect", matchId);
            pump.Ready.TrySetException(ex);
        }
        finally
        {
            lock (gate)
            {
                if (pumps.TryGetValue(matchId, out var active) && ReferenceEquals(active, pump)) pumps.Remove(matchId);
                foreach (var channel in pump.Subscribers) channel.Writer.TryComplete();
                pump.Subscribers.Clear();
            }
            pump.Stop.Dispose();
        }
    }

    public async IAsyncEnumerable<BallDto> ReadAsync(string matchId, int since, [EnumeratorCancellation] CancellationToken ct)
    {
        var (pump, channel) = Subscribe(matchId);
        var cursor = since;
        try
        {
            await pump.Ready.Task.WaitAsync(ct);
            while (true)
            {
                List<BallDto> rows;
                await using (var scope = scopes.CreateAsyncScope())
                    rows = await scope.ServiceProvider.GetRequiredService<IMatchRepository>().BallsSinceAsync(matchId, cursor, Batch, ct);
                foreach (var ball in rows)
                {
                    if (ball.Seq != cursor + 1) throw new InvalidOperationException("Persistent ball sequence gap.");
                    yield return ball;
                    cursor = ball.Seq;
                }
                if (rows.Count < Batch) break;
            }
            await foreach (var ball in channel.Reader.ReadAllAsync(ct))
            {
                if (ball.Seq <= cursor) continue;
                if (ball.Seq != cursor + 1) throw new InvalidOperationException("Live sequence gap; reconnect.");
                yield return ball;
                cursor = ball.Seq;
            }
        }
        finally { Unsubscribe(matchId, pump, channel); }
    }
}
