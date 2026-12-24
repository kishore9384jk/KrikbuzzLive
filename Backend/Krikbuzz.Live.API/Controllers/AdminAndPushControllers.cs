using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Krikbuzz.Live.API.Controllers;

[ApiController, Route("api/admin"), Authorize(Roles = Roles.Admin)]
public sealed class AdminDashboardController(IAdminMetricsRepository repository, AiQuotaGate gate,
    IOptions<AiOptions> settings, IOptions<GroqOptions> groq, IOptions<GeminiOptions> gemini) : ControllerBase
{
    [HttpGet("overview")]
    public Task<AdminOverviewDto> Overview(CancellationToken ct) => repository.OverviewAsync(ct);
    [HttpGet("ai-status")]
    public IActionResult AiStatus() => Ok(new
    {
        provider = settings.Value.Provider,
        fallbackProvider = settings.Value.FallbackProvider,
        backgroundEnabled = settings.Value.BackgroundEnabled,
        groqConfigured = !string.IsNullOrWhiteSpace(groq.Value.ApiKey) && !string.IsNullOrWhiteSpace(groq.Value.Model),
        geminiConfigured = !string.IsNullOrWhiteSpace(gemini.Value.ApiKey) && !string.IsNullOrWhiteSpace(gemini.Value.Model),
        groq = gate.Status("Groq"), gemini = gate.Status("Gemini")
    });
}

[ApiController, Route("api/push")]
public sealed class PushController(WicketSubscriptionService service) : ControllerBase
{
    [HttpGet("config")]
    public ActionResult<PushConfigurationDto> Configuration() => service.Configuration();
    [HttpGet("subscriptions"), Authorize]
    public Task<List<PushSubscriptionDto>> List(CancellationToken ct) => service.ListAsync(User.UserId(), ct);
    [HttpPost("matches/{id}"), Authorize]
    public async Task<ActionResult<PushSubscriptionDto>> Subscribe(string id, PushSubscribeDto dto, CancellationToken ct) =>
        StatusCode(201, await service.SubscribeAsync(User.UserId(), id, dto, ct));
    [HttpDelete("subscriptions/{id:guid}"), Authorize]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await service.DeleteAsync(User.UserId(), id, ct);
        return NoContent();
    }
}
