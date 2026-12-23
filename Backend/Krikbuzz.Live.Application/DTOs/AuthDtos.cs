using System.ComponentModel.DataAnnotations;

namespace Krikbuzz.Live.Application.DTOs;

public class RegisterRequestDto
{
    [Required, EmailAddress, MaxLength(254)] public string Email { get; set; } = "";
    [Required, StrongPassword] public string Password { get; set; } = "";
    [Required, StringLength(80, MinimumLength = 2)] public string Name { get; set; } = "";
}
public class LoginRequestDto
{
    [Required, MaxLength(254)] public string Email { get; set; } = "";
    [Required, MaxLength(128)] public string Password { get; set; } = "";
}
public class RefreshTokenRequestDto
{
    [Required, MaxLength(200)] public string RefreshToken { get; set; } = "";
}
public class RoleRequestDto
{
    [Required, RegularExpression("^(Fan|Admin)$")] public string Role { get; set; } = "";
}
public record UserResponseDto(Guid Id, string Name, string Email, string Role)
{
    public static UserResponseDto From(User u) => new(u.Id, u.Name, u.Email, u.Role);
}
public record AuthResponseDto(string Token, UserResponseDto User, string RefreshToken, DateTime ExpiresAt);
