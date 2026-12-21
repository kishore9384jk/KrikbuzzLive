
using KrikbuzzLive.API.DAL;
using KrikbuzzLive.API.DTOs.Auth;
using KrikbuzzLive.API.DTOs.Auth;
using KrikbuzzLive.API.Helpers;
using KrikbuzzLive.API.Models;
using KrikbuzzLive.API.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KrikbuzzLive.API.Services.Implementations;

public class AuthService : IAuthService
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public AuthService(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IJwtTokenService jwtTokenService,
    AppDbContext context)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _jwtTokenService = jwtTokenService;
        _context = context;
    }

    public async Task<(IdentityResult Result, SignupResponseDto? Response)>
    RegisterAsync(SignupRequestDto request)
    {
        var email = request.Email.Trim();

        var user = new ApplicationUser
        {
            Name = request.Name.Trim(),
            UserName = email,
            Email = email
        };

        var result = await _userManager.CreateAsync(user, request.Password);

        if (!result.Succeeded)
            return (result, null);

        var roleResult = await _userManager.AddToRoleAsync(user, "Fan");

        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            return (roleResult, null);
        }

        var response = new SignupResponseDto
        {
            Id = user.Id,
            Name = user.Name,
            Email = user.Email!,
            Role = "Fan"
        };

        return (IdentityResult.Success, response);
    }
    public async Task<(LoginResponseDto? Response, string? RefreshToken)>
    LoginAsync(LoginRequestDto request)
    {
        var user = await _userManager.FindByEmailAsync(
            request.Email.Trim());

        if (user == null
            )
            return (null, null);

        var result = await _signInManager.CheckPasswordSignInAsync(
            user, request.Password, lockoutOnFailure: true);

        if (!result.Succeeded)
            return (null, null);

        var roles = await _userManager.GetRolesAsync(user);

        var accessToken = _jwtTokenService.GenerateAccessToken(
            user, roles);

        var refreshToken = RefreshTokenHelper.Generate();

        var refreshEntity = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = RefreshTokenHelper.Hash(refreshToken),
            FamilyId = Guid.NewGuid(),
            CreatedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = DateTime.UtcNow.AddDays(7)
        };

        _context.RefreshTokens.Add(refreshEntity);
        await _context.SaveChangesAsync();

        var response = new LoginResponseDto
        {
            Token = accessToken,
            User = new UserResponseDto
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email!,
                Role = roles.FirstOrDefault() ?? "Fan"
            }
        };

        return (response, refreshToken);
    }
    public async Task<(LoginResponseDto? Response, string? RefreshToken)>
    RefreshAsync(string refreshToken)
    {
        var hash = RefreshTokenHelper.Hash(refreshToken);

        var existing = await _context.RefreshTokens
            .Include(x => x.User)
            .SingleOrDefaultAsync(x => x.TokenHash == hash);

        if (existing == null)
            return (null, null);

        // Reuse detection: a previously rotated token was presented.
        if (existing.RevokedAtUtc != null)
        {
            var familyTokens = await _context.RefreshTokens
                .Where(x => x.FamilyId == existing.FamilyId)
                .ToListAsync();

            foreach (var token in familyTokens)
                token.RevokedAtUtc ??= DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return (null, null);
        }

        if (existing.ExpiresAtUtc <= DateTime.UtcNow)
            return (null, null);

        var now = DateTime.UtcNow;
        var newRefreshToken = RefreshTokenHelper.Generate();
        var newHash = RefreshTokenHelper.Hash(newRefreshToken);

        existing.RevokedAtUtc = now;
        existing.ReplacedByTokenHash = newHash;

        var replacement = new RefreshToken
        {
            UserId = existing.UserId,
            TokenHash = newHash,
            FamilyId = existing.FamilyId,
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddDays(7)
        };

        _context.RefreshTokens.Add(replacement);

        var roles = await _userManager.GetRolesAsync(existing.User);
        var accessToken = _jwtTokenService.GenerateAccessToken(
            existing.User, roles);

        await _context.SaveChangesAsync();

        var response = new LoginResponseDto
        {
            Token = accessToken,
            User = new UserResponseDto
            {
                Id = existing.User.Id,
                Name = existing.User.Name,
                Email = existing.User.Email!,
                Role = roles.FirstOrDefault() ?? "Fan"
            }
        };

        return (response, newRefreshToken);
    }

    public async Task LogoutAsync(string refreshToken)
    {
        var hash = RefreshTokenHelper.Hash(refreshToken);

        var existing = await _context.RefreshTokens
            .SingleOrDefaultAsync(x => x.TokenHash == hash);

        if (existing == null || existing.RevokedAtUtc != null)
            return;

        existing.RevokedAtUtc = DateTime.UtcNow;

        await _context.SaveChangesAsync();
    }
}
