using Krikbuzz.Live.Domain.Rules;
using Krikbuzz.Live.Application.Interfaces;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text.Json;
using Xunit;

namespace Krikbuzz.Live.Tests;

public class ApiTests : IDisposable
{
    private readonly ApiFactory _app = new();
    public void Dispose() => _app.Dispose();

    private static Task<HttpResponseMessage> Simulate(HttpClient admin, int count) =>
        admin.PostAsJsonAsync("/api/matches/demo/simulate", new { count });
    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();

    [Fact]
    public async Task Health_and_jwks_expose_no_private_material()
    {
        var client = _app.CreateClient();
        Assert.Equal("ok", (await client.GetFromJsonAsync<JsonElement>("/api/health")).GetProperty("status").GetString());
        var key = (await client.GetFromJsonAsync<JsonElement>("/.well-known/jwks.json")).GetProperty("keys")[0];
        Assert.Equal("RS256", key.GetProperty("alg").GetString());
        Assert.False(key.TryGetProperty("d", out _));
    }

    [Fact]
    public async Task Invalid_jwt_and_fan_on_admin_route_are_rejected()
    {
        var anonymous = _app.CreateClient();
        anonymous.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not.a.token");
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Simulate(await _app.ClientAsync(), 1)).StatusCode);
    }

    [Fact]
    public async Task Weak_password_and_duplicate_email_are_rejected()
    {
        var client = _app.CreateClient();
        var weak = await client.PostAsJsonAsync("/api/auth/signup", new { email = "a@b.com", password = "weak", name = "Ann" });
        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);
        var body = new { email = "dup@b.com", password = "Str0ng!Passw0rd", name = "Ann" };
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/auth/signup", body)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/auth/signup", body)).StatusCode);
    }

    [Fact]
    public async Task Refresh_rotates_and_reuse_revokes_everything()
    {
        var client = _app.CreateClient();
        var first = (await _app.SignupAsync(client)).GetProperty("refreshToken").GetString();
        var rotated = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = first });
        rotated.EnsureSuccessStatusCode();
        var second = (await Json(rotated)).GetProperty("refreshToken").GetString();
        Assert.NotEqual(first, second);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = first })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = second })).StatusCode);
    }

    [Fact]
    public async Task Concurrent_refresh_succeeds_only_once()
    {
        var client = _app.CreateClient();
        var token = (await _app.SignupAsync(client)).GetProperty("refreshToken").GetString();
        var results = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ =>
            client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = token })));
        Assert.Single(results, r => r.IsSuccessStatusCode);
    }

    [Fact]
    public async Task Sequence_increases_and_since_filters()
    {
        var admin = await _app.ClientAsync(admin: true);
        (await Simulate(admin, 8)).EnsureSuccessStatusCode();
        var balls = (await admin.GetFromJsonAsync<JsonElement>("/api/matches/demo/balls?since=3")).GetProperty("balls");
        Assert.Equal([4, 5, 6, 7, 8], balls.EnumerateArray().Select(b => b.GetProperty("seq").GetInt32()));
    }

    [Fact]
    public async Task WebSocket_replays_then_goes_live_without_gaps_or_duplicates()
    {
        var admin = await _app.ClientAsync(admin: true);
        (await Simulate(admin, 20)).EnsureSuccessStatusCode();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var writing = Simulate(admin, 20); // overlaps the replay
        using var socket = await _app.Server.CreateWebSocketClient()
            .ConnectAsync(new Uri(_app.Server.BaseAddress, "ws?matchId=demo&since=5"), timeout.Token);
        var seen = new List<int>();
        var buffer = new byte[4096];
        while (seen.Count < 35)
        {
            var result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), timeout.Token);
            var message = JsonDocument.Parse(buffer.AsMemory(0, result.Count)).RootElement;
            if (message.GetProperty("type").GetString() == "ball") seen.Add(message.GetProperty("seq").GetInt32());
        }
        (await writing).EnsureSuccessStatusCode();
        Assert.Equal(Enumerable.Range(6, 35), seen);
    }

    [Fact]
    public async Task Predictions_reject_duplicates_and_started_overs_then_score()
    {
        var fan = await _app.ClientAsync();
        var admin = await _app.ClientAsync(admin: true);
        var body = new { innings = 1, over = 1, bucket = "6-10" };
        Assert.Equal(HttpStatusCode.Created, (await fan.PostAsJsonAsync("/api/matches/demo/predictions", body)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await fan.PostAsJsonAsync("/api/matches/demo/predictions", body)).StatusCode);
        (await Simulate(admin, 1)).EnsureSuccessStatusCode();
        var late = await (await _app.ClientAsync()).PostAsJsonAsync("/api/matches/demo/predictions", body);
        Assert.Equal(HttpStatusCode.Conflict, late.StatusCode);

        (await Simulate(admin, 30)).EnsureSuccessStatusCode(); // certainly completes over 1
        var balls = (await fan.GetFromJsonAsync<JsonElement>("/api/matches/demo/balls?since=0")).GetProperty("balls");
        var runs = balls.EnumerateArray().Where(b => b.GetProperty("over").GetInt32() == 1)
            .Sum(b => b.GetProperty("runs").GetInt32() + b.GetProperty("extras").GetInt32());
        var expected = runs is >= 6 and <= 10 ? 10 : 3;
        var board = await fan.GetFromJsonAsync<JsonElement>("/api/matches/demo/leaderboard");
        Assert.Equal(expected, board[0].GetProperty("totalPoints").GetInt32());
    }

    [Fact]
    public async Task Chat_blocks_abuse_and_limits_rate()
    {
        var fan = await _app.ClientAsync();
        Task<HttpResponseMessage> Say(string text) => fan.PostAsJsonAsync("/api/matches/demo/chat", new { text });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await Say("abuse")).StatusCode);
        for (var i = 0; i < 4; i++) Assert.Equal(HttpStatusCode.Created, (await Say("Great shot")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await Say("Great shot")).StatusCode);
    }

    [Fact]
    public async Task Ask_uses_database_numbers_and_refuses_the_unanswerable()
    {
        var admin = await _app.ClientAsync(admin: true);
        (await Simulate(admin, 12)).EnsureSuccessStatusCode();
        var innings = (await admin.GetFromJsonAsync<JsonElement>("/api/matches/demo")).GetProperty("innings")[0];
        async Task<string> Ask(string question) =>
            (await Json(await admin.PostAsJsonAsync("/api/matches/demo/ask", new { question }))).GetProperty("answer").GetString()!;
        Assert.Contains($"{innings.GetProperty("runs").GetInt32()} runs", await Ask("What is the score?"));
        Assert.StartsWith("I can't answer", await Ask("Who will win?"));
    }
}
