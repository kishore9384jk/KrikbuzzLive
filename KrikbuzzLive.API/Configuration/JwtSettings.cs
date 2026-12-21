
namespace KrikbuzzLive.API.Configuration;

public class JwtSettings
{
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 15;
    public string KeyDirectory { get; set; } = string.Empty;
}
