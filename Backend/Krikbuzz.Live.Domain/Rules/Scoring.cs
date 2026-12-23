namespace Krikbuzz.Live.Domain.Rules;

public record InningsSummary(int Runs, int Wickets, int LegalBalls, int Wides, int NoBalls, int Byes, int LegByes)
{
    public int ExtrasTotal => Wides + NoBalls + Byes + LegByes;
    public string Overs => $"{LegalBalls / 6}.{LegalBalls % 6}";
    public decimal RunRate => LegalBalls == 0 ? 0m : Math.Round(Runs * 6m / LegalBalls, 2);
}
public record BattingLine(int PlayerId, int Runs, int Balls, int Fours, int Sixes, bool IsOut, string? Dismissal);
public record BowlingLine(int PlayerId, int LegalBalls, int Maidens, int RunsConceded, int Wickets, int Wides, int NoBalls)
{
    public string Overs => $"{LegalBalls / 6}.{LegalBalls % 6}";
    public decimal Economy => LegalBalls == 0 ? 0m : Math.Round(RunsConceded * 6m / LegalBalls, 2);
}

/// <summary>Pure cricket rules. Runs = off the bat. Extras = wide, no-ball penalty, byes or leg-byes.</summary>
public static class ScoringEngine
{
    public static bool IsLegal(ExtraType type) => type is not (ExtraType.Wide or ExtraType.NoBall);
    private static bool BowlerCredit(WicketType? w) =>
        w is WicketType.Bowled or WicketType.Caught or WicketType.Lbw or WicketType.Stumped or WicketType.HitWicket;
    public static int Conceded(IBallFacts b) => b.Runs + (IsLegal(b.ExtraType) ? 0 : b.Extras);

    public static string? Validate(ExtraType type, int runs, int extras, bool wicket, WicketType? how)
    {
        if (!Enum.IsDefined(type) || (how is { } h && !Enum.IsDefined(h))) return "Unknown extra or wicket type.";
        if (runs is < 0 or > 6 || extras is < 0 or > 7) return "Runs or extras are out of range.";
        var ok = type switch
        {
            ExtraType.None => extras == 0,
            ExtraType.Wide => runs == 0 && extras >= 1,
            ExtraType.NoBall => extras == 1,
            _ => runs == 0 && extras >= 1
        };
        if (!ok) return $"Runs/extras are not valid for extra type {type}.";
        if (wicket != how.HasValue) return "wicketType is required exactly when wicket is true.";
        if (!wicket) return null;
        var allowed = type switch
        {
            ExtraType.None => true,
            ExtraType.Wide => how is WicketType.Stumped or WicketType.RunOut or WicketType.HitWicket or WicketType.ObstructingField,
            _ => how is WicketType.RunOut or WicketType.ObstructingField
        };
        return allowed ? null : $"{how} is not possible on a {type} delivery.";
    }

    public static InningsSummary Summarize(IEnumerable<IBallFacts> balls)
    {
        int runs = 0, wickets = 0, legal = 0, wd = 0, nb = 0, byes = 0, lb = 0;
        foreach (var b in balls)
        {
            runs += b.Runs + b.Extras;
            if (b.Wicket) wickets++;
            if (IsLegal(b.ExtraType)) legal++;
            switch (b.ExtraType)
            {
                case ExtraType.Wide: wd += b.Extras; break;
                case ExtraType.NoBall: nb += b.Extras; break;
                case ExtraType.Bye: byes += b.Extras; break;
                case ExtraType.LegBye: lb += b.Extras; break;
            }
        }
        return new(runs, wickets, legal, wd, nb, byes, lb);
    }

    public static List<BattingLine> Batting(IReadOnlyList<IBallFacts> balls) =>
        balls.SelectMany(b => new[] { b.BatsmanId, b.DismissedPlayerId ?? b.BatsmanId }).Distinct().Select(id =>
        {
            var faced = balls.Where(b => b.BatsmanId == id).ToList();
            var outBall = balls.FirstOrDefault(b => b.Wicket && (b.DismissedPlayerId ?? b.BatsmanId) == id);
            return new BattingLine(id, faced.Sum(b => b.Runs), faced.Count(b => b.ExtraType != ExtraType.Wide),
                faced.Count(b => b.Runs == 4), faced.Count(b => b.Runs == 6), outBall is not null, outBall?.WicketType?.ToString());
        }).ToList();

    public static List<BowlingLine> Bowling(IReadOnlyList<IBallFacts> balls) =>
        balls.GroupBy(b => b.BowlerId).Select(g => new BowlingLine(g.Key,
            g.Count(b => IsLegal(b.ExtraType)),
            g.GroupBy(b => b.OverNumber).Count(o => o.Count(b => IsLegal(b.ExtraType)) == 6 && o.Sum(Conceded) == 0),
            g.Sum(Conceded),
            g.Count(b => b.Wicket && BowlerCredit(b.WicketType)),
            g.Where(b => b.ExtraType == ExtraType.Wide).Sum(b => b.Extras),
            g.Count(b => b.ExtraType == ExtraType.NoBall))).ToList();

    /// <summary>Who is on strike for the next delivery. Zero means no batter is available.</summary>
    public static (int Striker, int NonStriker) NextBatters(IReadOnlyList<IBallFacts> balls, IReadOnlyList<int> order)
    {
        var striker = order[0];
        var other = order[1];
        var used = new HashSet<int> { striker, other };
        var legal = 0;
        foreach (var b in balls)
        {
            if (b.BatsmanId != striker)
            {
                if (b.BatsmanId == other) (striker, other) = (other, striker);
                else { striker = b.BatsmanId; used.Add(striker); }
            }
            var ran = b.ExtraType switch
            {
                ExtraType.Wide => b.Extras - 1,
                ExtraType.Bye or ExtraType.LegBye => b.Extras,
                _ => b.Runs
            };
            if (ran % 2 == 1) (striker, other) = (other, striker);
            if (b.Wicket)
            {
                var next = order.FirstOrDefault(p => !used.Contains(p));
                used.Add(next);
                if ((b.DismissedPlayerId ?? b.BatsmanId) == other) other = next; else striker = next;
            }
            if (IsLegal(b.ExtraType) && ++legal % 6 == 0) (striker, other) = (other, striker);
        }
        return (striker, other);
    }
}

public static class PredictionRules
{
    public static readonly string[] Buckets = ["0-5", "6-10", "11+"];
    public static string BucketFor(int runs) => runs <= 5 ? Buckets[0] : runs <= 10 ? Buckets[1] : Buckets[2];
    public static int Points(string predicted, string actual)
    {
        var distance = Math.Abs(Array.IndexOf(Buckets, predicted) - Array.IndexOf(Buckets, actual));
        return distance switch { 0 => 10, 1 => 3, _ => 0 };
    }
}

public static class FallbackCommentary
{
    public static string For(IBallFacts b) =>
        b.Wicket ? $"OUT! {b.WicketType} - a breakthrough for the bowling side." :
        b.ExtraType switch
        {
            ExtraType.Wide => $"Wide ball, {b.Extras} added to the total.",
            ExtraType.NoBall => $"No-ball! {b.Runs + b.Extras} from that delivery.",
            ExtraType.Bye => $"{b.Extras} bye(s) taken.",
            ExtraType.LegBye => $"{b.Extras} leg-bye(s) taken.",
            _ => b.Runs switch { 0 => "Dot ball.", 4 => "FOUR! Finds the boundary.", 6 => "SIX! That is huge.", 1 => "A single.", _ => $"{b.Runs} runs taken." }
        };
}
