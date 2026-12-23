using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text.Json;

// Read-only native WebSocket contract probe against a running real backend.
// Example: dotnet run --project tools/Krikbuzz.Live.LoadTest -- http://localhost:5080 50
var baseUri = new Uri(args.Length > 0 ? args[0] : "http://localhost:5080");
var count = args.Length > 1 ? int.Parse(args[1]) : 50;
if (count < 2 || count > 500) throw new ArgumentException("Client count must be 2–500.");
using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(90));
var ct = timeout.Token;
using var http = new HttpClient { BaseAddress = baseUri };
var health = await http.GetFromJsonAsync<JsonElement>("/api/health", ct);
if (health.GetProperty("status").GetString() != "ok") throw new InvalidOperationException("API health failed.");
var history = await http.GetFromJsonAsync<JsonElement>("/api/matches/demo/balls?since=0", ct);
var sequence = history.GetProperty("balls").EnumerateArray().LastOrDefault();
var cursor = sequence.ValueKind == JsonValueKind.Object ? sequence.GetProperty("seq").GetInt32() : 0;
var peers = new List<Peer>();
try
{
    for (var i = 0; i < count; i++) peers.Add(new Peer(cursor));
    await Task.WhenAll(peers.Select(p => p.ConnectAsync(baseUri, ct)));
    var threshold = peers.Max(p => p.Last) + 1;
    await WaitForAsync(() => peers.All(p => p.Events.ContainsKey(threshold + 2)), TimeSpan.FromSeconds(20));
    double maxSpread = 0, maxLag = 0;
    for (var seq = threshold; seq <= threshold + 2; seq++)
    {
        var arrivals = peers.Select(p => p.Events[seq]).ToArray();
        maxSpread = Math.Max(maxSpread, (arrivals.Max(x => x.Arrived) - arrivals.Min(x => x.Arrived)).TotalMilliseconds);
        maxLag = Math.Max(maxLag, arrivals.Max(x => (x.Arrived - x.Created).TotalMilliseconds));
    }
    Console.WriteLine($"Clients: {count}; common balls: #{threshold}–#{threshold + 2}");
    Console.WriteLine($"Worst arrival spread: {maxSpread:F1} ms; worst createdAt-to-arrival: {maxLag:F1} ms (synchronized clocks required).");
    if (maxSpread >= 1000 || maxLag >= 1000) throw new InvalidOperationException("1 second delivery budget exceeded.");
    var victim = peers[^1];
    var last = victim.Last;
    peers.RemoveAt(peers.Count - 1);
    await victim.DisposeAsync();
    await WaitForAsync(() => peers.All(p => p.Last >= last + 3), TimeSpan.FromSeconds(20));
    var resumed = new Peer(last);
    peers.Add(resumed);
    await resumed.ConnectAsync(baseUri, ct);
    await WaitForAsync(() => resumed.Last >= last + 3, TimeSpan.FromSeconds(10));
    for (var seq = last + 1; seq <= last + 3; seq++)
        if (!resumed.Events.ContainsKey(seq)) throw new InvalidOperationException("Replay missing a delivery.");
    Console.WriteLine($"PASS: {count} real WebSocket connections, sub-second fan-out, ordered reconnect replay #{last + 1}–#{last + 3}.");
}
finally
{
    await Task.WhenAll(peers.Select(p => p.DisposeAsync().AsTask()));
}

async Task WaitForAsync(Func<bool> predicate, TimeSpan duration)
{
    var deadline = DateTime.UtcNow + duration;
    while (!predicate())
    {
        foreach (var peer in peers)
            if (peer.Error is { } error) throw new InvalidOperationException("Peer receive loop failed.", error);
        if (DateTime.UtcNow > deadline) throw new TimeoutException("Live delivery wait timed out.");
        await Task.Delay(25, ct);
    }
}

public record Arrival(DateTimeOffset Arrived, DateTimeOffset Created);
public sealed class Peer(int since) : IAsyncDisposable
{
    private readonly ClientWebSocket socket = new();
    private readonly CancellationTokenSource stop = new();
    private Task? reader;
    private readonly int startingCursor = since;
    private int last = since;
    private Exception? error;
    public int Last => Volatile.Read(ref last);
    public Exception? Error => Volatile.Read(ref error);
    public ConcurrentDictionary<int, Arrival> Events { get; } = new();

    public async Task ConnectAsync(Uri root, CancellationToken ct)
    {
        var url = new UriBuilder(root) { Scheme = root.Scheme == "https" ? "wss" : "ws", Path = "/ws", Query = "matchId=demo&since=" + startingCursor }.Uri;
        await socket.ConnectAsync(url, ct);
        reader = ReadAsync();
    }

    private async Task ReadAsync()
    {
        try
        {
            var buffer = new byte[4096];
            while (!stop.IsCancellationRequested)
            {
                using var payload = new MemoryStream();
                WebSocketReceiveResult result;
                do
                {
                    result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), stop.Token);
                    if (result.MessageType == WebSocketMessageType.Close) throw new IOException("Socket closed before the test finished.");
                    payload.Write(buffer, 0, result.Count);
                } while (!result.EndOfMessage);
                using var doc = JsonDocument.Parse(payload.ToArray());
                var message = doc.RootElement;
                if (message.GetProperty("type").GetString() != "ball") continue;
                var seq = message.GetProperty("seq").GetInt32();
                if (seq != Last + 1) throw new InvalidOperationException($"Expected seq {Last + 1} but got {seq}.");
                Events[seq] = new(DateTimeOffset.UtcNow, message.GetProperty("createdAt").GetDateTimeOffset());
                Volatile.Write(ref last, seq);
            }
        }
        catch (Exception ex) { if (!stop.IsCancellationRequested) Volatile.Write(ref error, ex); }
    }

    public async ValueTask DisposeAsync()
    {
        await stop.CancelAsync();
        socket.Abort();
        if (reader is not null) await reader;
        socket.Dispose();
        stop.Dispose();
    }
}
