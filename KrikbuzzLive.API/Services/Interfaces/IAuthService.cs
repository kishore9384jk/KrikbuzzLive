using KrikbuzzLive.API.DTOs.Auth;
using Microsoft.AspNetCore.Identity;

namespace KrikbuzzLive.API.Services.Interfaces;

public interface IAuthService
{
    Task<(IdentityResult Result, SignupResponseDto? Response)>
        RegisterAsync(SignupRequestDto request);
    Task<(LoginResponseDto? Response, string? RefreshToken)>
    LoginAsync(LoginRequestDto request);

    Task<(LoginResponseDto? Response, string? RefreshToken)>
    RefreshAsync(string refreshToken);

    Task LogoutAsync(string refreshToken);
}