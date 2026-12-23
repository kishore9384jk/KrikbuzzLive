using Microsoft.Extensions.Options;

namespace Krikbuzz.Live.Infrastructure.BackgroundServices;

/// <summary>
/// Durable work is the pending Ball/InningsInsight row itself. A short lease atomically
/// claims work across instances. Failure retains the deterministic text and retries later.
/// The simulator and ball fan-out never await Gemini. Parallelism bounds provider load.
/// </summary>
public sealed class CommentaryBackgroundService(IServiceScopeFactory scopes, IRealtimeService realtime,
    IOptions<GeminiOptions> options, IConfiguration configuration, ILogger<CommentaryBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue("AI:BackgroundEnabled", true)) return;
        if (string.IsNullOrWhiteSpace(options.Value.ApiKey) || string.IsNullOrWhiteSpace(options.Value.Model))
        {
            logger.LogWarning("AI background worker disabled: configure Gemini:ApiKey and Gemini:Model. Pending commentary remains durable.");
            return;
        }
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                List<CommentaryWork> balls;
                List<InningsInsight> summaries;
                await using (var scope = scopes.CreateAsyncScope())
                {
                    var repository = scope.ServiceProvider.GetRequiredService<IInsightRepository>();
                    var now = DateTime.UtcNow;
                    balls = await repository.PendingBallsAsync(now, 12, stoppingToken);
                    summaries = await repository.PendingSummariesAsync(now, 2, stoppingToken);
                }
                await Parallel.ForEachAsync(balls, new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = stoppingToken }, ProcessBallAsync);
                await Parallel.ForEachAsync(summaries, new ParallelOptions { MaxDegreeOfParallelism = 2, CancellationToken = stoppingToken }, ProcessSummaryAsync);
                await Task.Delay(300, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "AI work scan failed; will retry.");
                await Task.Delay(1000, stoppingToken);
            }
        }
    }

    private async ValueTask ProcessBallAsync(CommentaryWork job, CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var repo = scope.ServiceProvider.GetRequiredService<IInsightRepository>();
            var now = DateTime.UtcNow;
            var lease = now.AddSeconds(Math.Max(60, options.Value.TimeoutSeconds + 30));
            if (!await repo.ClaimBallAsync(job.Id, now, lease, ct)) return;
            var text = await scope.ServiceProvider.GetRequiredService<ICommentaryService>().CreateAsync(job.Ball, ct);
            if (text is null) return; // lease expiry schedules retry, fallback remains visible
            if (await repo.CompleteBallAsync(job.Id, text, lease, ct))
                await realtime.PublishCommentaryAsync(new("commentary", job.Ball.MatchId, job.Ball.Seq, text), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { logger.LogWarning(ex, "AI commentary attempt failed for ball {Id}", job.Id); }
    }

    private async ValueTask ProcessSummaryAsync(InningsInsight job, CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var repo = scope.ServiceProvider.GetRequiredService<IInsightRepository>();
            var now = DateTime.UtcNow;
            var lease = now.AddSeconds(Math.Max(60, options.Value.TimeoutSeconds + 30));
            if (!await repo.ClaimSummaryAsync(job.Id, now, lease, ct)) return;
            var highlights = await scope.ServiceProvider.GetRequiredService<SummaryCommentaryService>().ArrangeAsync(job, ct);
            if (highlights is not null) await repo.CompleteSummaryAsync(job.Id, highlights, lease, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { logger.LogWarning(ex, "AI summary attempt failed for innings {Id}", job.Id); }
    }
}
