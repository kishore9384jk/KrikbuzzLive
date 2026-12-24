using Microsoft.Extensions.Options;

namespace Krikbuzz.Live.Infrastructure.BackgroundServices;

/// <summary>Claims bounded batches of durable jobs. The shared gateway reserves interactive quota,
/// prevents new provider calls during cooldown, and applies coarse limits. Scores never wait on this worker.</summary>
public sealed class CommentaryBackgroundService(IServiceScopeFactory scopes, IRealtimeService realtime,
    IOptions<AiOptions> options, IConfiguration configuration, ILogger<CommentaryBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue("AI:BackgroundEnabled", true)) return;
        var summaryTurn = false;
        var batchSize = Math.Clamp(options.Value.BatchSize, 1, 64);
        var flushAfter = TimeSpan.FromSeconds(Math.Clamp(options.Value.FlushAfterSeconds, 1, 600));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var ai = scope.ServiceProvider.GetRequiredService<IAIService>();
                if (ai.CanGenerateBackground)
                {
                    var repo = scope.ServiceProvider.GetRequiredService<IInsightRepository>();
                    var now = DateTime.UtcNow;
                    var summaries = await repo.PendingSummariesAsync(now, 1, stoppingToken);
                    var balls = await repo.PendingBallsAsync(now, batchSize, stoppingToken);
                    var ready = balls.Count >= batchSize || (balls.Count > 0 && now - balls[0].Ball.CreatedAt >= flushAfter);
                    if (summaries.Count > 0 && (summaryTurn || !ready))
                    {
                        await ProcessSummaryAsync(scope.ServiceProvider, summaries[0], stoppingToken);
                        summaryTurn = false;
                    }
                    else if (ready)
                    {
                        await ProcessBatchAsync(scope.ServiceProvider, balls, stoppingToken);
                        summaryTurn = true;
                    }
                }
                await Task.Delay(500, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "AI work scan failed; will retry.");
                await Task.Delay(2000, stoppingToken);
            }
        }
    }
    private async Task ProcessBatchAsync(IServiceProvider sp, List<CommentaryWork> jobs, CancellationToken ct)
    {
        var repo = sp.GetRequiredService<IInsightRepository>();
        var now = DateTime.UtcNow;
        var lease = now.AddMinutes(5);
        var claimed = new List<CommentaryWork>();
        foreach (var job in jobs)
            if (await repo.ClaimBallAsync(job.Id, now, lease, ct)) claimed.Add(job);
        if (claimed.Count == 0) return;
        var lines = await sp.GetRequiredService<ICommentaryService>().CreateBatchAsync(claimed.Select(x => x.Ball).ToArray(), ct);
        if (lines is null) return; // remains pending; no rapid retry loop
        for (var i = 0; i < claimed.Count; i++)
        {
            var job = claimed[i];
            if (await repo.CompleteBallAsync(job.Id, lines[i], lease, ct))
            {
                try { await realtime.PublishCommentaryAsync(new("commentary", job.Ball.MatchId, job.Ball.Seq, lines[i]), ct); }
                catch (Exception e) when (e is not OperationCanceledException) { logger.LogWarning("Commentary committed; publication failed for ball {Id}", job.Id); }
            }
        }
    }
    private async Task ProcessSummaryAsync(IServiceProvider sp, InningsInsight job, CancellationToken ct)
    {
        var repo = sp.GetRequiredService<IInsightRepository>();
        var now = DateTime.UtcNow;
        var lease = now.AddMinutes(5);
        if (!await repo.ClaimSummaryAsync(job.Id, now, lease, ct)) return;
        var highlights = await sp.GetRequiredService<SummaryCommentaryService>().ArrangeAsync(job, ct);
        if (highlights is not null) await repo.CompleteSummaryAsync(job.Id, highlights, lease, ct);
    }
}
