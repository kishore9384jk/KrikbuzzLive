using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Krikbuzz.Live.Application.Configurations;
using Krikbuzz.Live.Application.DTOs;
using Krikbuzz.Live.Application.Interfaces;
using Krikbuzz.Live.Application.Services;
using Krikbuzz.Live.Domain.Models;
using Krikbuzz.Live.Infrastructure.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Krikbuzz.Live.Tests;
public class V2Tests
{
    [Fact]
    public void Quota_reserves_foreground_requests_and_cooldown_blocks_immediate_retries()
    {
        var gate = new AiQuotaGate(TimeProvider.System);
        Assert.True(gate.Available("Groq", 3, 10, 1, 2, true, true, 1));
        Assert.False(gate.Available("Groq", 3, 10, 1, 2, true, true, 1));
        // Different provider to exercise reserve without the background minimum interval.
        Assert.True(gate.Available("Gemini", 2, 10, 1, 2, true, true, 1));
        Assert.False(gate.Available("Gemini", 2, 10, 1, 2, true, false, 1));
        Assert.True(gate.Available("Gemini", 2, 10, 1, 2, false, true, 1));
        Assert.False(gate.Available("Gemini", 2, 10, 1, 2, false, true, 1));
        gate.Failure("Groq", "HTTP 429", TimeSpan.FromMinutes(2));
        Assert.False(gate.Available("Groq", 100, 1000, 0, 0, false, true, 1));
    }

    [Fact]
    public async Task Provider_uses_Groq_bearer_and_Gemini_fallback_once_after_429()
    {
        var seen = new List<string>();
        var handler = new Handler(request =>
        {
            var h = request.RequestUri!.Host;
            seen.Add(h);
            if (h == "api.groq.com")
            {
                Assert.Equal("Bearer", request.Headers.Authorization!.Scheme);
                Assert.Equal("test-groq", request.Headers.Authorization.Parameter);
                return new HttpResponseMessage(HttpStatusCode.TooManyRequests);
            }
            Assert.Equal("test-gemini", request.Headers.GetValues("x-goog-api-key").Single());
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"candidates":[{"content":{"parts":[{"text":"{\"allowed\":true}"}]}}]}""", Encoding.UTF8, "application/json")
            };
        });
        var gate = new AiQuotaGate(TimeProvider.System);
        using var http = new HttpClient(handler);
        var service = new ProviderAIService(http, Options.Create(new AiOptions { Provider = "Groq", FallbackProvider = "Gemini" }),
            Options.Create(new GroqOptions { ApiKey = "test-groq" }),
            Options.Create(new GeminiOptions { ApiKey = "test-gemini", Model = "test-model" }), gate,
            NullLogger<ProviderAIService>.Instance);
        Assert.Equal("""{"allowed":true}""", await service.GenerateAsync("moderate as JSON", "hello", true, default));
        Assert.Equal("""{"allowed":true}""", await service.GenerateAsync("moderate as JSON", "hello", true, default));
        Assert.Equal(new[] {"api.groq.com", "generativelanguage.googleapis.com", "generativelanguage.googleapis.com"}, seen);
    }

    [Fact]
    public async Task Commentary_batch_validates_every_selection_and_rejects_wrong_count()
    {
        BallDto B(int seq, int runs) => new("ball", seq, "demo", 1, 1, seq, runs, 0, ExtraType.None, true, false, null, 1, 2, null, null, DateTime.UtcNow);
        var balls = new[] { B(1, 4), B(2, 6) };
        Assert.Null(await new CommentaryService(new FixedAI("""{"choices":[0]}""")).CreateBatchAsync(balls, default));
        Assert.Null(await new CommentaryService(new FixedAI("""{"choices":[0,99]}""")).CreateBatchAsync(balls, default));
        var lines = await new CommentaryService(new FixedAI("""{"choices":[0,0]}""")).CreateBatchAsync(balls, default);
        Assert.Equal(new[] { "FOUR! Four runs off the bat.", "SIX! Six runs off the bat." }, lines);
    }

    [Fact]
    public async Task Admin_matchmaking_controls_and_offline_snapshot_keep_existing_contract()
    {
        await using var app = new ApiFactory();
        using var admin = await app.ClientAsync(true);
        using var fan = await app.ClientAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await fan.GetAsync("/api/admin/overview")).StatusCode);
        var overview = await admin.GetFromJsonAsync<JsonElement>("/api/admin/overview");
        Assert.True(overview.GetProperty("teams").GetInt32() >= 2);
        var teams = await admin.GetFromJsonAsync<JsonElement>("/api/teams");
        var created = await admin.PostAsJsonAsync("/api/matches", new { name = "V2 match", teamAId = teams[0].GetProperty("id").GetInt32(),
            teamBId = teams[1].GetProperty("id").GetInt32(), oversPerInnings = 3, startTime = DateTime.UtcNow.AddHours(1), autoSimulate = false });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.Forbidden, (await fan.PostAsJsonAsync($"/api/matches/{id}/control", new {action = "start"})).StatusCode);
        var start = await admin.PostAsJsonAsync($"/api/matches/{id}/control", new {action = "resume"});
        Assert.True((await start.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("autoSimulate").GetBoolean());
        var pause = await admin.PostAsJsonAsync($"/api/matches/{id}/control", new {action = "pause"});
        Assert.False((await pause.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("autoSimulate").GetBoolean());
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync("/api/matches/demo/control", new {action = "pause"})).StatusCode);
        // Required contract does not demand a simulate body.
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/matches/{id}/simulate", null)).StatusCode);
        var snap = await fan.GetFromJsonAsync<JsonElement>($"/api/matches/{id}/snapshot");
        Assert.Equal(1, snap.GetProperty("lastSeq").GetInt32());
        Assert.Equal(id, snap.GetProperty("matchId").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await fan.PostAsJsonAsync($"/api/matches/{id}/predictions", new {innings = 1, over = 3, bucket = "0-5"})).StatusCode);
    }

    [Fact]
    public async Task Chat_history_excludes_rejected_messages_and_push_configuration_starts_disabled()
    {
        await using var app = new ApiFactory();
        using var fan = await app.ClientAsync();
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await fan.PostAsJsonAsync("/api/matches/demo/chat", new {text = "abuse"})).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await fan.PostAsJsonAsync("/api/matches/demo/chat", new {text = "great catch"})).StatusCode);
        var list = await fan.GetFromJsonAsync<JsonElement>("/api/matches/demo/chat");
        Assert.Single(list.EnumerateArray());
        Assert.Equal("great catch", list[0].GetProperty("text").GetString());
        var push = await fan.GetFromJsonAsync<JsonElement>("/api/push/config");
        Assert.False(push.GetProperty("enabled").GetBoolean());
    }

    [Theory]
    [InlineData("https://fcm.googleapis.com/fcm/send/token", true)]
    [InlineData("http://fcm.googleapis.com/fcm/send/token", false)]
    [InlineData("https://127.0.0.1/anything", false)]
    [InlineData("https://fcm.googleapis.com.attacker.example/path", false)]
    [InlineData("https://user:pass@fcm.googleapis.com/abc", false)]
    [InlineData("https://fcm.googleapis.com:8443/abc", false)]
    public void Push_endpoints_are_restricted(string endpoint, bool valid) =>
        Assert.Equal(valid, WicketSubscriptionService.ValidEndpoint(endpoint));

    private sealed class Handler(Func<HttpRequestMessage,HttpResponseMessage> handle) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) => Task.FromResult(handle(request));
    }
    private sealed class FixedAI(string value) : IAIService
    {
        public Task<string?> GenerateAsync(string instruction, string input, bool json, CancellationToken ct) => Task.FromResult<string?>(value);
    }
}
