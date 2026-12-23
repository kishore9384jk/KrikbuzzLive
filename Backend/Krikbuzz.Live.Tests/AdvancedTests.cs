using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Krikbuzz.Live.Application.DTOs;
using Krikbuzz.Live.Application.Services;
using Krikbuzz.Live.Domain.Models;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace Krikbuzz.Live.Tests;

public class AdvancedTests
{
    [Fact]
    public async Task Jwt_can_be_independently_verified_using_published_jwks_and_tampering_is_rejected()
    {
        await using var app = new ApiFactory();
        var client = app.CreateClient();
        var auth = await app.SignupAsync(client);
        var token = auth.GetProperty("token").GetString()!;
        var parsed = new JsonWebToken(token);
        var jwks = await client.GetFromJsonAsync<JsonElement>("/.well-known/jwks.json");
        var match = jwks.GetProperty("keys").EnumerateArray().Single(x => x.GetProperty("kid").GetString() == parsed.Kid);
        Assert.Equal("RS256", parsed.Alg);
        Assert.False(match.TryGetProperty("d", out _));
        using var rsa = RSA.Create();
        rsa.ImportParameters(new RSAParameters
        {
            Modulus = Base64UrlEncoder.DecodeBytes(match.GetProperty("n").GetString()),
            Exponent = Base64UrlEncoder.DecodeBytes(match.GetProperty("e").GetString())
        });
        var parameters = new TokenValidationParameters
        {
            IssuerSigningKey = new RsaSecurityKey(rsa) { KeyId = parsed.Kid },
            ValidIssuer = "krikbuzz-live", ValidAudience = "krikbuzz-clients",
            ValidateIssuer = true, ValidateAudience = true, ValidateIssuerSigningKey = true, ValidateLifetime = true,
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256]
        };
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, parameters);
        Assert.True(result.IsValid);
        Assert.Equal("Fan", parsed.GetClaim("role").Value);

        var parts = token.Split('.');
        var sig = Base64UrlEncoder.DecodeBytes(parts[2]);
        sig[0] ^= 1;
        parts[2] = Base64UrlEncoder.Encode(sig);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", string.Join('.', parts));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Durable_ball_commentary_is_completed_by_async_worker_and_rest_replay_has_update()
    {
        await using var app = new ApiFactory(enableAiWorker: true);
        var admin = await app.ClientAsync(admin: true);
        (await admin.PostAsJsonAsync("/api/matches/demo/simulate", new { count = 1 })).EnsureSuccessStatusCode();
        var deadline = DateTime.UtcNow.AddSeconds(12);
        string? text = null;
        while (DateTime.UtcNow < deadline)
        {
            var balls = await admin.GetFromJsonAsync<JsonElement>("/api/matches/demo/balls?since=0");
            text = balls.GetProperty("balls")[0].GetProperty("commentary").GetString();
            if (text!.StartsWith("Over ")) break;
            await Task.Delay(200);
        }
        Assert.StartsWith("Over ", text);
    }

    [Fact]
    public async Task Finished_innings_summary_has_exactly_three_persisted_highlights_and_ai_order()
    {
        await using var app = new ApiFactory(enableAiWorker: true);
        var admin = await app.ClientAsync(admin: true);
        var teams = await admin.GetFromJsonAsync<JsonElement>("/api/teams");
        var create = await admin.PostAsJsonAsync("/api/matches", new
        {
            name = "Short match", teamAId = teams[0].GetProperty("id").GetInt32(),
            teamBId = teams[1].GetProperty("id").GetInt32(), oversPerInnings = 1, startTime = DateTime.UtcNow
        });
        create.EnsureSuccessStatusCode();
        var match = (await create.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();
        (await admin.PostAsJsonAsync($"/api/matches/{match}/simulate", new { count = 30 })).EnsureSuccessStatusCode();
        var deadline = DateTime.UtcNow.AddSeconds(12);
        JsonElement summary = default;
        while (DateTime.UtcNow < deadline)
        {
            summary = await admin.GetFromJsonAsync<JsonElement>($"/api/matches/{match}/innings/1/summary");
            if (summary.GetProperty("aiGenerated").GetBoolean()) break;
            await Task.Delay(200);
        }
        Assert.True(summary.GetProperty("aiGenerated").GetBoolean());
        Assert.Equal(3, summary.GetProperty("highlights").GetArrayLength());
        Assert.Contains("took",summary.GetProperty("highlights")[0].GetString());
    }

    [Fact]
    public async Task Commentary_rejects_free_form_hallucination_and_out_of_range_choice()
    {
        var ball = new BallDto("ball", 1, "demo", 1, 1, 1, 4, 0, ExtraType.None, true, false, null, 1, 2, null, null, DateTime.UtcNow);
        Assert.Null(await new CommentaryService(new StubAI("A player hit 99 runs!")).CreateAsync(ball, default));
        Assert.Null(await new CommentaryService(new StubAI("{\"choice\":99}")).CreateAsync(ball, default));
        Assert.Equal("FOUR! Four runs off the bat.", await new CommentaryService(new StubAI("{\"choice\":0}")).CreateAsync(ball, default));
    }
}
