using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;

namespace Krikbuzz.Live.Application.Services;

public interface IAuthService
{
    Task<AuthResponseDto> SignupAsync(RegisterRequestDto dto, CancellationToken ct);
    Task<AuthResponseDto> LoginAsync(LoginRequestDto dto, CancellationToken ct);
    Task<AuthResponseDto> RefreshAsync(string refreshToken, CancellationToken ct);
    Task LogoutAsync(string refreshToken, CancellationToken ct);
    Task<UserResponseDto> GetAsync(Guid userId, CancellationToken ct);
    Task<UserResponseDto> SetRoleAsync(Guid userId, string role, CancellationToken ct);
}

public class AuthService(IUserRepository users, IJwtTokenService jwt, IPasswordService hasher,
    JwtOptions options, ILogger<AuthService> logger) : IAuthService
{

    public async Task<AuthResponseDto> SignupAsync(RegisterRequestDto dto, CancellationToken ct)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        if (await users.FindByEmailAsync(email, ct) is not null) throw AppException.Conflict("Email is already registered.");
        var user = new User { Email = email, Name = dto.Name.Trim(), Role = Roles.Fan };
        user.PasswordHash = hasher.Hash(user, dto.Password);
        users.Add(user);
        var response = Issue(user, out _);
        await users.SaveAsync(ct); // unique index covers concurrent signups
        return response;
    }

    public async Task<AuthResponseDto> LoginAsync(LoginRequestDto dto, CancellationToken ct)
    {
        var user = await users.FindByEmailAsync(dto.Email.Trim().ToLowerInvariant(), ct);
        // Always verify a hash so response time does not reveal whether the email exists.
        var result = hasher.Verify(user, dto.Password);
        if (user is null || result == PasswordCheck.Failed) throw AppException.Unauthorized("Invalid email or password.");
        if (result == PasswordCheck.RehashNeeded) user.PasswordHash = hasher.Hash(user, dto.Password);
        var response = Issue(user, out _);
        await users.SaveAsync(ct);
        return response;
    }

    public async Task<AuthResponseDto> RefreshAsync(string refreshToken, CancellationToken ct)
    {
        // The result is null on reuse so that the revocation is committed before we reject.
        var response = await users.InTransactionAsync<AuthResponseDto?>(async () =>
        {
            var current = await users.FindTokenAsync(Hash(refreshToken), ct)
                ?? throw AppException.Unauthorized("Invalid refresh token.");
            if (current.RevokedAt is null && current.ExpiresAt <= DateTime.UtcNow)
                throw AppException.Unauthorized("Refresh token expired.");
            var user = await users.FindByIdAsync(current.UserId, ct) ?? throw AppException.Unauthorized("Invalid refresh token.");
            var next = Issue(user, out var nextHash);
            if (current.RevokedAt is not null || !await users.TryRevokeAsync(current.Id, nextHash, ct))
            {
                logger.LogWarning("Refresh token reuse detected for user {UserId}", user.Id);
                await users.RevokeAllAsync(user.Id, ct);
                return null; // the unsaved replacement token is discarded
            }
            await users.SaveAsync(ct);
            return next;
        }, ct);
        return response ?? throw AppException.Unauthorized("Refresh token reuse detected. Please log in again.");
    }

    public async Task LogoutAsync(string refreshToken, CancellationToken ct)
    {
        var token = await users.FindTokenAsync(Hash(refreshToken), ct);
        if (token is not null) await users.TryRevokeAsync(token.Id, null, ct);
    }

    public async Task<UserResponseDto> GetAsync(Guid userId, CancellationToken ct) =>
        UserResponseDto.From(await users.FindByIdAsync(userId, ct) ?? throw AppException.NotFound("User not found."));

    public async Task<UserResponseDto> SetRoleAsync(Guid userId, string role, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(userId, ct) ?? throw AppException.NotFound("User not found.");
        user.Role = role;
        await users.SaveAsync(ct);
        await users.RevokeAllAsync(userId, ct);
        return UserResponseDto.From(user);
    }

    private AuthResponseDto Issue(User user, out string refreshHash)
    {
        var raw = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(48));
        refreshHash = Hash(raw);
        users.AddToken(new RefreshToken
        {
            UserId = user.Id, TokenHash = refreshHash,
            ExpiresAt = DateTime.UtcNow.AddDays(options.RefreshTokenDays)
        });
        var (token, expiresAt) = jwt.Create(user);
        return new(token, UserResponseDto.From(user), raw, expiresAt);
    }

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
