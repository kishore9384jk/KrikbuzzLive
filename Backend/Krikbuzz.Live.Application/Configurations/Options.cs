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

public class GroqOptions
{
    public string ApiKey { get; set; } = "";
    public string Model { get; set; } = "openai/gpt-oss-20b";
    public int TimeoutSeconds { get; set; } = 30;
}
public class AiOptions
{
    public string Provider { get; set; } = "Groq";
    public string FallbackProvider { get; set; } = "";
    public bool BackgroundEnabled { get; set; } = true;
    public int BatchSize { get; set; } = 24;
    public int FlushAfterSeconds { get; set; } = 30;
    public int BackgroundMinIntervalSeconds { get; set; } = 15;
    public int GroqRequestsPerMinute { get; set; } = 10;
    public int GroqRequestsPerDay { get; set; } = 100;
    public int GeminiRequestsPerMinute { get; set; } = 5;
    public int GeminiRequestsPerDay { get; set; } = 20;
    public int ReserveInteractivePerMinute { get; set; } = 3;
    public int ReserveInteractivePerDay { get; set; } = 10;
}
public class PushOptions
{
    public bool Enabled { get; set; }
    public string Subject { get; set; } = "";
    public string PublicKey { get; set; } = "";
    public string PrivateKey { get; set; } = "";
    public int PollSeconds { get; set; } = 5;
    public int MaxSubscriptionsPerUser { get; set; } = 10;
}
