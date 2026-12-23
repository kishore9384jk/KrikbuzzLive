namespace Krikbuzz.Live.Domain.Models;

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = Roles.Fan;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
