
using Azure;
using Azure.Core;
using KrikbuzzLive.API.DTOs.Auth;
using KrikbuzzLive.API.Models;
using KrikbuzzLive.API.Services.Implementations;
using KrikbuzzLive.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using KrikbuzzLive.API.Models;

namespace KrikbuzzLive.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("signup")]
    public async Task<IActionResult> Signup(
        SignupRequestDto request)
    {
        var (result, response) =
            await _authService.RegisterAsync(request);

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                errors = result.Errors.Select(e => e.Description)
            });
        }

        return StatusCode(
            StatusCodes.Status201Created,
            response);
    }
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequestDto request)
    {
        var (response, refreshToken) =
            await _authService.LoginAsync(request);

        if (response == null || refreshToken == null)
            return Unauthorized(new { message = "Invalid email or password." });

        Response.Cookies.Append("refreshToken", refreshToken,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                Expires = DateTimeOffset.UtcNow.AddDays(7),
                Path = "/api/auth"
            });

        return Ok(response);
    }
    


// Add these methods inside your existing AuthController.

[HttpPost("refresh")]
public async Task<IActionResult> Refresh()
{
    if (!IsTrustedOrigin())
        return Forbid();

    var refreshToken = Request.Cookies["refreshToken"];

    if (string.IsNullOrWhiteSpace(refreshToken))
        return Unauthorized();

    var (response, newRefreshToken) =
        await _authService.RefreshAsync(refreshToken);

    if (response == null || newRefreshToken == null)
    {
        Response.Cookies.Delete("refreshToken", new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            Path = "/api/auth"
        });

        return Unauthorized();
    }

    SetRefreshCookie(newRefreshToken);
    return Ok(response);
}

[HttpPost("logout")]
public async Task<IActionResult> Logout()
{
    if (!IsTrustedOrigin())
        return Forbid();

    var refreshToken = Request.Cookies["refreshToken"];

    if (!string.IsNullOrWhiteSpace(refreshToken))
        await _authService.LogoutAsync(refreshToken);

    Response.Cookies.Delete("refreshToken", new CookieOptions
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Lax,
        Path = "/api/auth"
    });

    return NoContent();
}

[Authorize]
[HttpGet("me")]
public async Task<IActionResult> Me(
    [FromServices] UserManager<ApplicationUser> userManager)
{
    var userId = User.FindFirstValue("sub");

    if (string.IsNullOrWhiteSpace(userId))
        return Unauthorized();

    var user = await userManager.FindByIdAsync(userId);

    if (user == null)
        return Unauthorized();

    var roles = await userManager.GetRolesAsync(user);

    return Ok(new
    {
        id = user.Id,
        name = user.Name,
        email = user.Email,
        role = roles.FirstOrDefault() ?? "Fan"
    });
}

private void SetRefreshCookie(string token)
{
    Response.Cookies.Append("refreshToken", token,
        new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            Expires = DateTimeOffset.UtcNow.AddDays(7),
            Path = "/api/auth"
        });
}

private bool IsTrustedOrigin()
{
    var origin = Request.Headers.Origin.ToString();

    return origin == "http://localhost:4200"
        || origin == "https://localhost:4200";
}

}
