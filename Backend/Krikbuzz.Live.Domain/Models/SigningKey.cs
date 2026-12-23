namespace Krikbuzz.Live.Domain.Models;

public class SigningKey
{
    public int Id { get; set; }
    public string KeyId { get; set; } = "";
    public string PublicKey { get; set; } = "";
    public string ProtectedPrivateKeyReference { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    /// <summary>Null while active. Once retired, the time the public key stops being published.</summary>
    public DateTime? ExpiresAt { get; set; }
    public bool IsActive { get; set; }
}
