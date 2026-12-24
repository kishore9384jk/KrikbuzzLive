using System.Net;
using System.Text.Json;
using WebPush;

namespace Krikbuzz.Live.Infrastructure.BackgroundServices;

/// <summary>Independent from ball creation. Claims persistent subscription cursors; never sends historical
/// wickets older than five minutes. Browser service-worker notification tags deduplicate retries.</summary>
public sealed class WicketPushBackgroundService(IServiceScopeFactory scopes, IHttpClientFactory clients,
    PushOptions options, ILogger<WicketPushBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Enabled || new[] {options.Subject, options.PublicKey, options.PrivateKey}.Any(string.IsNullOrWhiteSpace)) return;
        var poll = TimeSpan.FromSeconds(Math.Clamp(options.PollSeconds, 2, 60));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                List<WicketSubscription> due;
                await using (var scope = scopes.CreateAsyncScope())
                    due = await scope.ServiceProvider.GetRequiredService<IWicketSubscriptionRepository>().DueAsync(DateTime.UtcNow, 100, stoppingToken);
                await Parallel.ForEachAsync(due, new ParallelOptions { MaxDegreeOfParallelism = 8, CancellationToken = stoppingToken },
                    (row, ct) => SendAsync(row, poll, ct));
                await Task.Delay(poll, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception e) { logger.LogWarning("Push scan failed: {Error}", e.GetType().Name); await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken); }
        }
    }
    private async ValueTask SendAsync(WicketSubscription row, TimeSpan poll, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var repo = scope.ServiceProvider.GetRequiredService<IWicketSubscriptionRepository>();
        var now = DateTime.UtcNow;
        var lease = now.AddMinutes(2);
        if (!await repo.ClaimAsync(row.Id, now, lease, ct)) return;
        if (!WicketSubscriptionService.ValidEndpoint(row.Endpoint)) { await repo.RemoveExpiredAsync(row.Id, lease, ct); return; }
        var ball = await repo.NextWicketAsync(row.MatchId, row.LastSeq, ct);
        if (ball is null) { await repo.AdvanceAsync(row.Id, lease, row.LastSeq, now.Add(poll), ct); return; }
        if (ball.CreatedAt < now.AddMinutes(-5)) { await repo.AdvanceAsync(row.Id, lease, ball.Seq, now, ct); return; }
        var payload = new WicketNotification("wicket", "Wicket! Krikbuzz Live",
            $"Innings {ball.Innings}, over {ball.Over}, delivery {ball.Ball}: {ball.WicketType}.",
            ball.MatchId, ball.Seq, $"/matches/{Uri.EscapeDataString(ball.MatchId)}", $"wicket-{ball.MatchId}-{ball.Seq}");
        try
        {
            using var http = clients.CreateClient("wicket-push");
            using var sender = new WebPushClient(http);
            var target = new PushSubscription(row.Endpoint, row.P256dh, row.Auth);
            var details = new VapidDetails(options.Subject, options.PublicKey, options.PrivateKey);
            var webOptions = new Dictionary<string, object> { ["vapidDetails"] = details, ["TTL"] = 120 };
            // Angular service worker consumes notification/title/body; native worker can use the top-level metadata.
            var json = JsonSerializer.Serialize(new
            {
                payload.Type, payload.MatchId, payload.Seq, payload.Url, payload.Tag,
                notification = new { title = payload.Title, body = payload.Body, tag = payload.Tag,
                    data = new { url = payload.Url, matchId = payload.MatchId, seq = payload.Seq, onActionClick = new { @default = new { operation = "navigateLastFocusedOrOpen", url = payload.Url } } } }
            }, JsonSerializerOptions.Web);
            await sender.SendNotificationAsync(target, json, webOptions, ct);
            await repo.AdvanceAsync(row.Id, lease, ball.Seq, DateTime.UtcNow, ct);
        }
        catch (WebPushException ex) when (ex.StatusCode is HttpStatusCode.Gone or HttpStatusCode.NotFound)
        { await repo.RemoveExpiredAsync(row.Id, lease, ct); }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogWarning("Wicket notification failed for subscription {Id}: {Error}", row.Id, ex.GetType().Name);
            // lease expiry retries; never log the private browser endpoint or keys
        }
    }
}
