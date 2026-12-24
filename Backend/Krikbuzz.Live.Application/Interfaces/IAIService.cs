namespace Krikbuzz.Live.Application.Interfaces;

public interface IAIService
{
    /// <summary>Returns null when the model is unavailable; callers decide the fallback.</summary>
    bool CanGenerateBackground => true;
    Task<string?> GenerateBackgroundAsync(string instruction, string input, bool json, CancellationToken ct)
        => GenerateAsync(instruction, input, json, ct);
    Task<string?> GenerateAsync(string instruction, string input, bool json, CancellationToken ct);
}

