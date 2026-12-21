
using KrikbuzzLive.API.Security.KeyManagement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace KrikbuzzLive.API.Controllers;

[ApiController]
[Route(".well-known/jwks.json")]
public class JwksController : ControllerBase
{
    private readonly RsaKeyProvider _keyProvider;

    public JwksController(RsaKeyProvider keyProvider)
    {
        _keyProvider = keyProvider;
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult GetJwks()
    {
        var parameters = _keyProvider.SigningKey.Rsa!
            .ExportParameters(false);

        return Ok(new
        {
            keys = new[]
            {
                new
                {
                    kty = "RSA",
                    use = "sig",
                    kid = _keyProvider.SigningKey.KeyId,
                    alg = SecurityAlgorithms.RsaSha256,
                    n = Base64UrlEncoder.Encode(parameters.Modulus!),
                    e = Base64UrlEncoder.Encode(parameters.Exponent!)
                }
            }
        });
    }
}
