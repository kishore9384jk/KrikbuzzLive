using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Krikbuzz.Live.API.Controllers;

[ApiController, Route("api/auth"), EnableRateLimiting("auth")]
public class AuthController(IAuthService auth) : ControllerBase
{
    [HttpPost("signup")]
    public async Task<ActionResult<AuthResponseDto>> Signup(RegisterRequestDto dto, CancellationToken ct) =>
        StatusCode(201, await auth.SignupAsync(dto, ct));

    [HttpPost("login")]
    public Task<AuthResponseDto> Login(LoginRequestDto dto, CancellationToken ct) => auth.LoginAsync(dto, ct);

    [HttpPost("refresh")]
    public Task<AuthResponseDto> Refresh(RefreshTokenRequestDto dto, CancellationToken ct) => auth.RefreshAsync(dto.RefreshToken, ct);

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(RefreshTokenRequestDto dto, CancellationToken ct)
    {
        await auth.LogoutAsync(dto.RefreshToken, ct);
        return NoContent();
    }

    [Authorize, HttpGet("me")]
    public Task<UserResponseDto> Me(CancellationToken ct) => auth.GetAsync(User.UserId(), ct);
}

[ApiController, Route("api/admin"), Authorize(Roles = Roles.Admin)]
public class AdminController(IAuthService auth) : ControllerBase
{
    [HttpPost("users/{id:guid}/role")]
    public Task<UserResponseDto> SetRole(Guid id, RoleRequestDto dto, CancellationToken ct) => auth.SetRoleAsync(id, dto.Role, ct);
}
