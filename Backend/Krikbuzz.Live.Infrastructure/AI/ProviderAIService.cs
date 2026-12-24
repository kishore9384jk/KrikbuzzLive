using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Krikbuzz.Live.Infrastructure.AI;

/// <summary>Groq and Gemini adapters behind the application port. Only provider-independent JSON is returned.
/// No credentials, prompts or raw provider errors are logged. Failed moderation remains fail-closed.</summary>
public sealed class ProviderAIService(HttpClient http, IOptions<AiOptions> settings, IOptions<GroqOptions> groq,
    IOptions<GeminiOptions> gemini, AiQuotaGate gate, ILogger<ProviderAIService> logger) : IAIService
{
    private record Provider(string Name, string Key, string Model, int Timeout, int Rpm, int Rpd);
    private IEnumerable<Provider> Providers()
    {
        var o = settings.Value;
        var names = new[] { o.Provider, o.FallbackProvider }.Distinct(StringComparer.OrdinalIgnoreCase);
        foreach (var name in names)
        {
            Provider? p = name.ToLowerInvariant() switch
            {
                "groq" => new("Groq", groq.Value.ApiKey, groq.Value.Model, groq.Value.TimeoutSeconds, o.GroqRequestsPerMinute, o.GroqRequestsPerDay),
                "gemini" => new("Gemini", gemini.Value.ApiKey, gemini.Value.Model, gemini.Value.TimeoutSeconds, o.GeminiRequestsPerMinute, o.GeminiRequestsPerDay),
                _ => null
            };
            if (p is not null && !string.IsNullOrWhiteSpace(p.Key) && !string.IsNullOrWhiteSpace(p.Model)) yield return p;
        }
    }
    private bool Available(Provider p, bool background, bool acquire) => gate.Available(p.Name, p.Rpm, p.Rpd,
        settings.Value.ReserveInteractivePerMinute, settings.Value.ReserveInteractivePerDay, background, acquire,
        settings.Value.BackgroundMinIntervalSeconds);
    public bool CanGenerateBackground => Providers().Any(p => Available(p, true, false));
    public Task<string?> GenerateAsync(string instruction, string input, bool json, CancellationToken ct) => Generate(instruction, input, json, false, ct);
    public Task<string?> GenerateBackgroundAsync(string instruction, string input, bool json, CancellationToken ct) => Generate(instruction, input, json, true, ct);
    private async Task<string?> Generate(string instruction, string input, bool json, bool background, CancellationToken ct)
    {
        foreach (var p in Providers())
        {
            if (!Available(p, background, true)) continue;
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(p.Timeout, 3, 120)));
            try
            {
                using var request = Build(p, instruction, input, json);
                using var response = await http.SendAsync(request, timeout.Token);
                if (!response.IsSuccessStatusCode)
                {
                    var status = (int)response.StatusCode;
                    var retry = response.Headers.RetryAfter?.Delta;
                    if (retry is null && response.Headers.RetryAfter?.Date is { } date) retry = date - DateTimeOffset.UtcNow;
                    gate.Failure(p.Name, $"HTTP {status}", retry, status is 400 or 401 or 403 or 404);
                    logger.LogWarning("{Provider} returned HTTP {Status}; cooldown applied.", p.Name, status);
                    continue;
                }
                using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(timeout.Token));
                var text = p.Name == "Groq"
                    ? doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()
                    : string.Concat(doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts").EnumerateArray()
                        .Where(x => !(x.TryGetProperty("thought", out var thought) && thought.ValueKind == JsonValueKind.True))
                        .Select(x => x.TryGetProperty("text", out var t) ? t.GetString() : null));
                if (string.IsNullOrWhiteSpace(text)) { gate.Failure(p.Name, "empty-response"); continue; }
                if (json)
                {
                    using var output = JsonDocument.Parse(text);
                    if (output.RootElement.ValueKind != JsonValueKind.Object) { gate.Failure(p.Name, "invalid-json-object"); continue; }
                }
                gate.Success(p.Name);
                return text.Trim();
            }
            catch (Exception e) when (e is HttpRequestException or JsonException or KeyNotFoundException or IndexOutOfRangeException
                or InvalidOperationException || (e is OperationCanceledException && !ct.IsCancellationRequested))
            {
                gate.Failure(p.Name, e is OperationCanceledException ? "timeout" : "invalid-or-unavailable-response");
                logger.LogWarning("{Provider} AI request failed: {Error}; cooldown applied.", p.Name, e.GetType().Name);
            }
        }
        return null;
    }
    private static HttpRequestMessage Build(Provider p, string instruction, string input, bool json)
    {
        if (p.Name == "Groq")
        {
            var r = new HttpRequestMessage(HttpMethod.Post, "https://api.groq.com/openai/v1/chat/completions");
            r.Headers.Authorization = new AuthenticationHeaderValue("Bearer", p.Key);
            r.Content = JsonContent.Create(new
            {
                model = p.Model,
                messages = new[] { new { role = "system", content = instruction }, new { role = "user", content = input } },
                response_format = new { type = json ? "json_object" : "text" }
            });
            return r;
        }
        else
        {
            var r = new HttpRequestMessage(HttpMethod.Post, $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(p.Model)}:generateContent");
            r.Headers.Add("x-goog-api-key", p.Key);
            r.Content = JsonContent.Create(new
            {
                systemInstruction = new { parts = new[] { new { text = instruction } } },
                contents = new[] { new { role = "user", parts = new[] { new { text = input } } } },
                generationConfig = new { responseMimeType = json ? "application/json" : "text/plain" }
            });
            return r;
        }
    }
}
