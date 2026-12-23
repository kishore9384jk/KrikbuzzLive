using Microsoft.Extensions.Options;

namespace Krikbuzz.Live.Infrastructure.BackgroundServices;

/// <summary>
/// Every instance ticks, but the "is a ball due" check runs inside the SQL match lock,
/// so only one instance produces each delivery and another takes over if one dies.
/// </summary>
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
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IBallService>().RecordAsync(Match.DemoId, ctx =>
                    ctx.LastBallAt is { } last && DateTime.UtcNow - last < interval ? null : BallGenerator.Next(ctx, Random.Shared),
                    stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                logger.LogError(ex, "Simulator tick failed");
                await Task.Delay(1000, stoppingToken);
            }
        }
    }
}
