namespace Krikbuzz.Live.Application.Configurations;

public class JwtOptions
{
    public string Issuer { get; set; } = "";
    public string Audience { get; set; } = "";
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;
    public int KeyRotationDays { get; set; } = 30;
}
public class KeyStorageOptions
{
    public string Path { get; set; } = "keys";
    public string? CertificatePath { get; set; }
    public string? CertificatePassword { get; set; }
}
public class GeminiOptions
{
    public string ApiKey { get; set; } = "";
    public string Model { get; set; } = "";
    public int TimeoutSeconds { get; set; } = 5;
}
public class SimulatorOptions
{
    public bool Enabled { get; set; } = true;
    public int IntervalMs { get; set; } = 2000;
}
