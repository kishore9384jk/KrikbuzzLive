using Microsoft.EntityFrameworkCore;

namespace Krikbuzz.Live.Infrastructure.Repositories;

public class MatchRepository(AppDbContext db) : IMatchRepository
{
    public Task<List<Match>> ListAsync(CancellationToken ct) => db.Matches.AsNoTracking().OrderByDescending(m => m.CreatedAt).ToListAsync(ct);
    public Task<List<string>> AutoMatchIdsAsync(DateTime now, CancellationToken ct) => db.Matches.AsNoTracking()
        .Where(m => m.Id == Match.DemoId || (m.AutoSimulate && m.Status != MatchStatus.Completed
            && (m.Status == MatchStatus.Live || m.StartTime <= now))).Select(m => m.Id).ToListAsync(ct);
    public Task<Match?> GetAsync(string id, CancellationToken ct) => db.Matches.FirstOrDefaultAsync(m => m.Id == id, ct);
    public Task<List<Team>> TeamsAsync(CancellationToken ct) => db.Teams.AsNoTracking().Include(t => t.Players).OrderBy(t => t.Id).ToListAsync(ct);
    public Task<Team?> TeamAsync(int id, CancellationToken ct) => db.Teams.AsNoTracking().Include(t => t.Players).FirstOrDefaultAsync(t => t.Id == id, ct);
    public Task<List<Innings>> InningsAsync(string matchId, int from, int to, CancellationToken ct) =>
        db.Innings.AsNoTracking().Where(i => i.MatchId == matchId && i.InningsNumber >= from && i.InningsNumber <= to)
            .OrderBy(i => i.InningsNumber).ToListAsync(ct);
    public Task<List<Ball>> InningsBallsAsync(int inningsId, CancellationToken ct) =>
        db.Balls.AsNoTracking().Where(b => b.InningsId == inningsId).OrderBy(b => b.Seq).ToListAsync(ct);

    public async Task<List<BallDto>> BallsSinceAsync(string matchId, int since, int take, CancellationToken ct)
    {
        var rows = await (from b in db.Balls.AsNoTracking()
                          join i in db.Innings.AsNoTracking() on b.InningsId equals i.Id
                          where b.MatchId == matchId && b.Seq > since
                          orderby b.Seq
                          select new { Ball = b, i.InningsNumber }).Take(take).ToListAsync(ct);
        return rows.Select(r => BallDto.From(r.Ball, r.InningsNumber)).ToList();
    }

    public async Task<int> MaxSeqAsync(string matchId, CancellationToken ct) =>
        await db.Balls.Where(b => b.MatchId == matchId).MaxAsync(b => (int?)b.Seq, ct) ?? 0;
    public Task<DateTime?> LastBallAtAsync(string matchId, CancellationToken ct) =>
        db.Balls.Where(b => b.MatchId == matchId).OrderByDescending(b => b.Seq).Select(b => (DateTime?)b.CreatedAt).FirstOrDefaultAsync(ct);
    public Task<Ball?> BallAsync(long id, CancellationToken ct) => db.Balls.FirstOrDefaultAsync(b => b.Id == id, ct);
    public void Add(Match match) => db.Matches.Add(match);
    public void Add(Innings innings) => db.Innings.Add(innings);
    public void Add(Ball ball) => db.Balls.Add(ball);
    public void Add(Team team) => db.Teams.Add(team);
    public Task SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
