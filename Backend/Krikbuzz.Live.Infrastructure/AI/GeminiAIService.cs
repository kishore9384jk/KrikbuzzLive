using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Krikbuzz.Live.Infrastructure.AI;

public class GeminiAIService(HttpClient http, IOptions<GeminiOptions> options, ILogger<GeminiAIService> logger) : IAIService
{
    public async Task<string?> GenerateAsync(string instruction, string input, bool json, CancellationToken ct)
    {
        var o = options.Value;
        if (string.IsNullOrWhiteSpace(o.ApiKey) || string.IsNullOrWhiteSpace(o.Model)) return null;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post,
                $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(o.Model)}:generateContent");
            request.Headers.Add("x-goog-api-key", o.ApiKey);
            request.Content = JsonContent.Create(new
            {
                systemInstruction = new { parts = new[] { new { text = instruction } } },
                contents = new[] { new { role = "user", parts = new[] { new { text = input } } } },
                generationConfig = new { responseMimeType = json ? "application/json" : "text/plain" }
            });
            using var response = await http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Gemini returned {Status}", (int)response.StatusCode);
                return null;
            }
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            var parts = doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts");
            var text = string.Concat(parts.EnumerateArray()
                .Where(p => !(p.TryGetProperty("thought", out var t) && t.ValueKind == JsonValueKind.True))
                .Select(p => p.TryGetProperty("text", out var v) ? v.GetString() : null)).Trim();
            return text.Length == 0 ? null : text;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or KeyNotFoundException
            or IndexOutOfRangeException or InvalidOperationException || (ex is OperationCanceledException && !ct.IsCancellationRequested))
        {
            logger.LogWarning("Gemini request failed: {Error}", ex.GetType().Name);
            return null;
        }
    }
}
