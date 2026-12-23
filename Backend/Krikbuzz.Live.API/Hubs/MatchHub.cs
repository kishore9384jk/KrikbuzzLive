using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Krikbuzz.Live.API.Hubs;

public class MatchHub(BallFeed feed, IMatchRepository matches) : Hub
{
    public static string Group(string matchId) => $"match:{matchId}";

    /// <summary>Commentary updates arrive through the group.</summary>
    public async Task JoinMatch(string matchId)
    {
        await RequireMatchAsync(matchId);
        await Groups.AddToGroupAsync(Context.ConnectionId, Group(matchId));
    }
    public Task LeaveMatch(string matchId) => Groups.RemoveFromGroupAsync(Context.ConnectionId, Group(matchId));

    /// <summary>Replay after <paramref name="since"/>, then live, strictly ordered.</summary>
    public async Task<IAsyncEnumerable<BallDto>> StreamBalls(string matchId, int since, CancellationToken cancellationToken)
    {
        await RequireMatchAsync(matchId);
        return feed.ReadAsync(matchId, Math.Max(0, since), cancellationToken);
    }

    private async Task RequireMatchAsync(string matchId)
    {
        if (await matches.GetAsync(matchId, Context.ConnectionAborted) is null) throw new HubException("Match not found.");
    }
}

[Authorize]
public class ChatHub(IMatchService matches) : Hub
{
    public async Task JoinMatch(string matchId)
    {
        await matches.EnsureExistsAsync(matchId, Context.ConnectionAborted);
        await Groups.AddToGroupAsync(Context.ConnectionId, MatchHub.Group(matchId));
    }
    public Task LeaveMatch(string matchId) => Groups.RemoveFromGroupAsync(Context.ConnectionId, MatchHub.Group(matchId));
}
