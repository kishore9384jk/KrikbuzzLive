
using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace KrikbuzzLive.API.Security.KeyManagement;

public class RsaKeyProvider
{
    public RsaSecurityKey SigningKey { get; }

    public RsaKeyProvider(IConfiguration configuration)
    {
        var directory = configuration["Jwt:KeyDirectory"];

        if (string.IsNullOrWhiteSpace(directory))
        {
            directory = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "KrikbuzzLive",
                "Keys");
        }

        Directory.CreateDirectory(directory);

        var keyPath = Path.Combine(directory, "signing-private.pem");
        var rsa = RSA.Create();

        if (File.Exists(keyPath))
        {
            rsa.ImportFromPem(File.ReadAllText(keyPath));
        }
        else
        {
            rsa.KeySize = 3072;

            var privateKey = rsa.ExportRSAPrivateKeyPem();

            using var stream = new FileStream(
                keyPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None);

            using var writer = new StreamWriter(stream);
            writer.Write(privateKey);
        }

        var publicKeyBytes = rsa.ExportSubjectPublicKeyInfo();
        var keyHash = SHA256.HashData(publicKeyBytes);

        var keyId = Base64UrlEncoder.Encode(keyHash);

        SigningKey = new RsaSecurityKey(rsa)
        {
            KeyId = keyId
        };
    }
}
