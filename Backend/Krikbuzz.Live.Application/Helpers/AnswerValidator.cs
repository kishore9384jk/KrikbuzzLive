using System.Text.RegularExpressions;

namespace Krikbuzz.Live.Application.Helpers;

/// <summary>Accepts an AI rephrasing only if it keeps every number, in order, and every name.</summary>
public static partial class AnswerValidator
{
    [GeneratedRegex(@"\d+(\.\d+)?")] private static partial Regex Numbers();
    [GeneratedRegex(@"\b(zero|one|two|three|four|five|six|seven|eight|nine|ten|eleven|twelve|twenty|thirty|forty|fifty|hundred|dozen|double|triple|half|no|not|never)\b", RegexOptions.IgnoreCase)]
    private static partial Regex RiskyWords();

    public static bool IsFaithful(string facts, string answer, IEnumerable<string> requiredNames) =>
        answer.Length is > 0 and <= 500
        && Numbers().Matches(facts).Select(m => m.Value).SequenceEqual(Numbers().Matches(answer).Select(m => m.Value))
        && !RiskyWords().IsMatch(answer)
        && requiredNames.All(n => answer.Contains(n, StringComparison.OrdinalIgnoreCase));
}
