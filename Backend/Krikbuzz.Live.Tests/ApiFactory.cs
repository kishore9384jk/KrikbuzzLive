using Krikbuzz.Live.Domain.Rules;
using Krikbuzz.Live.Application.Interfaces;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Krikbuzz.Live.Infrastructure.Data;
using Krikbuzz.Live.Application.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Krikbuzz.Live.Tests;

/// <summary>Real pipeline on a temporary SQLite file, simulator off, deterministic AI.</summary>
public class ApiFactory(bool enableAiWorker = false) : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@test.local";
    public readonly string AdminPassword = $"Aa1!{Guid.NewGuid():N}";
    private readonly string _dir = Directory.CreateTempSubdirectory("krik").FullName;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Simulator:Enabled", "false");
        builder.UseSetting("AI:BackgroundEnabled", enableAiWorker ? "true" : "false");
        builder.UseSetting("AI:BatchSize", "1");
        builder.UseSetting("AI:FlushAfterSeconds", "1");
        builder.UseSetting("Push:Enabled", "false");
        if (enableAiWorker)
        {
            builder.UseSetting("Gemini:ApiKey", "fixture-not-a-real-key");
            builder.UseSetting("Gemini:Model", "fixture");
        }
        builder.UseSetting("KeyStorage:Path", Path.Combine(_dir, "keys"));
        builder.UseSetting("Admin:Email", AdminEmail);
        builder.UseSetting("Admin:Password", AdminPassword);
        builder.UseSetting("RateLimits:AuthPerMinute", "1000");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(o => o.UseSqlite($"Data Source={Path.Combine(_dir, "test.db")}"));
            services.RemoveAll<IAIService>();
            services.AddSingleton<IAIService, FakeAI>();
        });
    }

    public async Task<JsonElement> SignupAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/auth/signup",
            new { email = $"{Guid.NewGuid():N}@test.local", password = "Str0ng!Passw0rd", name = "Test Fan" });
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    public async Task<HttpClient> ClientAsync(bool admin = false)
    {
        var client = CreateClient();
        var auth = admin
            ? await (await client.PostAsJsonAsync("/api/auth/login", new { email = AdminEmail, password = AdminPassword }))
                .Content.ReadFromJsonAsync<JsonElement>()
            : await SignupAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.GetProperty("token").GetString());
        return client;
    }
}

/// <summary>Deterministic test AI: blocks abuse and selects factual commentary/summary options.</summary>
public class FakeAI : IAIService
{
    public Task<string?> GenerateAsync(string instruction, string input, bool json, CancellationToken ct) =>
        Task.FromResult<string?>(instruction.StartsWith("You moderate")
            ? $"{{\"allowed\":{(input.Contains("abuse") ? "false" : "true")}}}"
            : instruction.StartsWith("You write cricket commentary") ? "{\"choice\":1}"
            : instruction.StartsWith("Order the three") ? "{\"order\":[2,0,1]}" : null);
}
