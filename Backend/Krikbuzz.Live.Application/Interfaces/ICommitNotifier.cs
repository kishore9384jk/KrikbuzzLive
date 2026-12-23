namespace Krikbuzz.Live.Application.Interfaces;

/// <summary>Non-blocking hint after commit; persistent replay is the source of truth.</summary>
public interface ICommitNotifier { void BallCommitted(string matchId); }
