namespace Krikbuzz.Live.Application.Interfaces;

public interface IMatchRepository
{
    Task<List<Match>> ListAsync(CancellationToken ct);
    Task<List<string>> AutoMatchIdsAsync(DateTime now, CancellationToken ct);
    Task<Match?> GetAsync(string id, CancellationToken ct);
    Task<List<Team>> TeamsAsync(CancellationToken ct);
    Task<Team?> TeamAsync(int id, CancellationToken ct);
    Task<List<Innings>> InningsAsync(string matchId, int from, int to, CancellationToken ct);
    Task<List<Ball>> InningsBallsAsync(int inningsId, CancellationToken ct);
    Task<List<BallDto>> BallsSinceAsync(string matchId, int since, int take, CancellationToken ct);
    Task<int> MaxSeqAsync(string matchId, CancellationToken ct);
    Task<DateTime?> LastBallAtAsync(string matchId, CancellationToken ct);
    Task<Ball?> BallAsync(long id, CancellationToken ct);
    void Add(Match match);
    void Add(Innings innings);
    void Add(Ball ball);
    void Add(Team team);
    Task SaveAsync(CancellationToken ct);
}
