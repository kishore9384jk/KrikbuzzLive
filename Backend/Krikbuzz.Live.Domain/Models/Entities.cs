namespace Krikbuzz.Live.Domain.Models;

public static class Roles { public const string Fan = "Fan"; public const string Admin = "Admin"; }
public enum MatchStatus { Scheduled, Live, Completed }
public enum ExtraType { None, Wide, NoBall, Bye, LegBye }
public enum WicketType { Bowled, Caught, Lbw, RunOut, Stumped, HitWicket, ObstructingField }

public interface IBallFacts
{
    int OverNumber { get; }
    int Runs { get; }
    int Extras { get; }
    ExtraType ExtraType { get; }
    bool Wicket { get; }
    WicketType? WicketType { get; }
    int BatsmanId { get; }
    int BowlerId { get; }
    int? DismissedPlayerId { get; }
}
