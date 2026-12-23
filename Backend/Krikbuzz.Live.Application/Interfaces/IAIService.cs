namespace Krikbuzz.Live.Application.Interfaces;

public interface IAIService
{
    /// <summary>Returns null when the model is unavailable; callers decide the fallback.</summary>
    Task<string?> GenerateAsync(string instruction, string input, bool json, CancellationToken ct);
}

