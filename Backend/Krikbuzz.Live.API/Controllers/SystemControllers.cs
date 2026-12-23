using System.Buffers.Text;
using Microsoft.AspNetCore.Mvc;

namespace Krikbuzz.Live.API.Controllers;

[ApiController]
public class HealthController : ControllerBase
{
    [HttpGet("api/health")]
    public IActionResult Get() => Ok(new { status = "ok" });
}

[ApiController]
public class JWKSController(KeyRing ring) : ControllerBase
{
    [HttpGet(".well-known/jwks.json")]
    public IActionResult Get()
    {
        Response.Headers.CacheControl = "public, max-age=60";
        return Ok(new
        {
            keys = ring.PublicKeys.Select(k => new
            {
                kty = "RSA", use = "sig", alg = "RS256", kid = k.KeyId,
                n = Base64Url.EncodeToString(k.Parameters.Modulus!), e = Base64Url.EncodeToString(k.Parameters.Exponent!)
            })
        });
    }
}
