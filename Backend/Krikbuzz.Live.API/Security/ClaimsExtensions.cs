using System.Security.Claims;

namespace Krikbuzz.Live.API.Security;

public static class ClaimsExtensions
{
    public static Guid UserId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirst("sub")?.Value, out var id) ? id : throw AppException.Unauthorized("Invalid token subject.");
}
