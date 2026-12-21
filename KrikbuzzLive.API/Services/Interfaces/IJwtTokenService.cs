using KrikbuzzLive.API.Models;

namespace KrikbuzzLive.API.Services.Interfaces;

public interface IJwtTokenService
{
    string GenerateAccessToken(
        ApplicationUser user,
        IList<string> roles);
}