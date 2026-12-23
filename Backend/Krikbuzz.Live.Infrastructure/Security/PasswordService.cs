using Microsoft.AspNetCore.Identity;

namespace Krikbuzz.Live.Infrastructure.Security;

public sealed class PasswordService(IPasswordHasher<User> hasher) : IPasswordService
{
    // Always verify against a real PBKDF2 hash, even when no account exists.
    private static readonly User Dummy = new();
    private static readonly string DummyHash = new PasswordHasher<User>().HashPassword(Dummy, Guid.NewGuid().ToString("N"));

    public string Hash(User user, string password) => hasher.HashPassword(user, password);

    public PasswordCheck Verify(User? user, string password)
    {
        var result = hasher.VerifyHashedPassword(user ?? Dummy, user?.PasswordHash ?? DummyHash, password);
        if (user is null || result == PasswordVerificationResult.Failed) return PasswordCheck.Failed;
        return result == PasswordVerificationResult.SuccessRehashNeeded ? PasswordCheck.RehashNeeded : PasswordCheck.Valid;
    }
}
