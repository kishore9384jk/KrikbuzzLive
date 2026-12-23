using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;

namespace Krikbuzz.Live.Infrastructure.Security;

/// <summary>Stores private keys as Data Protection ciphertext; the database only holds a file reference.</summary>
public class RSAKeyManager(IDataProtectionProvider protection, IOptions<KeyStorageOptions> options)
{
    private readonly IDataProtector _protector = protection.CreateProtector("Krikbuzz.JwtSigningKeys.v1");
    private readonly string _directory = Path.GetFullPath(options.Value.Path);

    public SigningKey Create()
    {
        Directory.CreateDirectory(_directory);
        using var rsa = RSA.Create(3072);
        var kid = Guid.NewGuid().ToString("N");
        var reference = $"{kid}.key";
        File.WriteAllBytes(Path.Combine(_directory, reference), _protector.Protect(rsa.ExportPkcs8PrivateKey()));
        return new SigningKey
        {
            KeyId = kid, ProtectedPrivateKeyReference = reference, IsActive = true, CreatedAt = DateTime.UtcNow,
            PublicKey = Convert.ToBase64String(rsa.ExportSubjectPublicKeyInfo())
        };
    }

    public RSA LoadPrivate(string reference)
    {
        var bytes = _protector.Unprotect(File.ReadAllBytes(Path.Combine(_directory, Path.GetFileName(reference))));
        var rsa = RSA.Create();
        rsa.ImportPkcs8PrivateKey(bytes, out _);
        CryptographicOperations.ZeroMemory(bytes);
        return rsa;
    }

    public void Delete(string reference) => File.Delete(Path.Combine(_directory, Path.GetFileName(reference)));
}
