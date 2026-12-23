namespace Krikbuzz.Live.Application.Services;

/// <summary>Weighted random delivery consistent with the current strike and bowler.</summary>
public static class BallGenerator
{
    public static BallInputDto Next(MatchContext ctx, Random random)
    {
        var order = ctx.Batting.Players.OrderBy(p => p.BattingOrder).Select(p => p.Id).ToList();
        var bowlers = ctx.Bowling.Players.OrderBy(p => p.BattingOrder).TakeLast(5).Select(p => p.Id).ToList();
        var (striker, _) = ScoringEngine.NextBatters(ctx.Balls, order);
        var over = ScoringEngine.Summarize(ctx.Balls).LegalBalls / 6 + 1;
        var bowler = ctx.Balls.FirstOrDefault(b => b.OverNumber == over)?.BowlerId ?? bowlers[(over - 1) % bowlers.Count];
        if (ctx.Balls.All(b => b.OverNumber != over) && ctx.Balls.LastOrDefault()?.BowlerId == bowler)
            bowler = bowlers[(bowlers.IndexOf(bowler) + 1) % bowlers.Count];

        var x = new BallInputDto { BatsmanId = striker, BowlerId = bowler };
        var roll = random.Next(100);
        if (roll < 32) x.Runs = 0;
        else if (roll < 62) x.Runs = 1;
        else if (roll < 71) x.Runs = 2;
        else if (roll < 72) x.Runs = 3;
        else if (roll < 82) x.Runs = 4;
        else if (roll < 87) x.Runs = 6;
        else if (roll < 91) { x.ExtraType = ExtraType.Wide; x.Extras = 1; }
        else if (roll < 92) { x.ExtraType = ExtraType.NoBall; x.Extras = 1; x.Runs = random.Next(2); }
        else if (roll < 93) { x.ExtraType = ExtraType.Bye; x.Extras = 1; }
        else if (roll < 95) { x.ExtraType = ExtraType.LegBye; x.Extras = 1; }
        else
        {
            x.Wicket = true;
            WicketType[] kinds = [WicketType.Bowled, WicketType.Caught, WicketType.Caught, WicketType.Lbw, WicketType.RunOut, WicketType.Stumped];
            x.WicketType = kinds[random.Next(kinds.Length)];
        }
        return x;
    }
}
