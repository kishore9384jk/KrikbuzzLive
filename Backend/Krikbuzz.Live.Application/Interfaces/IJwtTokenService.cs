namespace Krikbuzz.Live.Application.Interfaces;

public interface IJwtTokenService { (string Token, DateTime ExpiresAt) Create(User user); }

