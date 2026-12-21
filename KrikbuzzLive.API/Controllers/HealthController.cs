using KrikbuzzLive.API.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace KrikbuzzLive.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    /// <summary>Reports whether the API is running.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(HealthResponseDto), StatusCodes.Status200OK)]
    public ActionResult<HealthResponseDto> Get() => Ok(new HealthResponseDto("ok"));
}
