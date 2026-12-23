using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Xunit;

namespace Krikbuzz.Live.Tests;

public class SignalRTests
{
    [Fact]
    public async Task Approved_chat_message_reaches_two_authenticated_websocket_fans_in_match_group()
    {
        await using var app = new ApiFactory();
        var fan1 = await app.ClientAsync();
        var fan2 = await app.ClientAsync();
        var token1 = fan1.DefaultRequestHeaders.Authorization!.Parameter!;
        var token2 = fan2.DefaultRequestHeaders.Authorization!.Parameter!;

        HubConnection Create(string token) => new HubConnectionBuilder()
            .WithUrl(new Uri(app.Server.BaseAddress, "/hubs/chat"), options =>
            {
                options.Transports = HttpTransportType.WebSockets;
                options.SkipNegotiation = true;
                options.AccessTokenProvider = () => Task.FromResult<string?>(token);
                options.WebSocketFactory = async (context, ct) =>
                {
                    var client = app.Server.CreateWebSocketClient();
                    client.ConfigureRequest = req => req.Headers.Authorization = "Bearer " + token;
                    var uri = new UriBuilder(context.Uri) { Scheme = "ws" }.Uri;
                    return await client.ConnectAsync(uri, ct);
                };
            }).Build();

        await using var hub1 = Create(token1);
        await using var hub2 = Create(token2);
        var received1 = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        var received2 = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        hub1.On<JsonElement>("chat", msg => received1.TrySetResult(msg));
        hub2.On<JsonElement>("chat", msg => received2.TrySetResult(msg));
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await hub1.StartAsync(timeout.Token);
        await hub2.StartAsync(timeout.Token);
        await hub1.InvokeAsync("JoinMatch", "demo", timeout.Token);
        await hub2.InvokeAsync("JoinMatch", "demo", timeout.Token);
        var response = await fan1.PostAsJsonAsync("/api/matches/demo/chat", new { text = "Excellent boundary!" });
        response.EnsureSuccessStatusCode();
        var messages = await Task.WhenAll(received1.Task.WaitAsync(timeout.Token), received2.Task.WaitAsync(timeout.Token));
        Assert.All(messages, m => Assert.Equal("Excellent boundary!", m.GetProperty("text").GetString()));
        Assert.Equal(messages[0].GetProperty("id").GetInt64(), messages[1].GetProperty("id").GetInt64());
    }
}
