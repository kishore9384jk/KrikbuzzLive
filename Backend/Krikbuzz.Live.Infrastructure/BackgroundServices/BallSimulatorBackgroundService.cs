using Microsoft.Extensions.Options;

namespace Krikbuzz.Live.Infrastructure.BackgroundServices;

/// <summary>Demo is always live; administrators may opt other matches into automatic play.
/// Each match's due check and ball creation share its SQL transaction lock.</summary>
public class BallSimulatorBackgroundService(IServiceScopeFactory scopes, IOptions<SimulatorOptions> options,
    ILogger<BallSimulatorBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled) return;
        var interval = TimeSpan.FromMilliseconds(Math.Clamp(options.Value.IntervalMs, 500, 2500));
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(250));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                List<string> ids;
                await using (var scan = scopes.CreateAsyncScope())
                    ids = await scan.ServiceProvider.GetRequiredService<IMatchRepository>().AutoMatchIdsAsync(DateTime.UtcNow, stoppingToken);
                await Parallel.ForEachAsync(ids, new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = stoppingToken },
                    async (id, ct) =>
                    {
                        try
                        {
                            await using var scope = scopes.CreateAsyncScope();
                            await scope.ServiceProvider.GetRequiredService<IBallService>().RecordAsync(id, ctx =>
                            {
                                if (id != Match.DemoId && (!ctx.Match.AutoSimulate ||
                                    (ctx.Match.Status == MatchStatus.Scheduled && ctx.Match.StartTime > DateTime.UtcNow))) return null;
                                return ctx.LastBallAt is { } last && DateTime.UtcNow - last < interval
                                    ? null : BallGenerator.Next(ctx, Random.Shared);
                            }, ct);
                        }
                        catch (AppException e) when (e.Status == 409) { } // a concurrent delivery completed this match
                    });
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Simulator tick failed"); await Task.Delay(1000, stoppingToken); }
        }
    }
}
