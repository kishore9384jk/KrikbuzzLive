namespace Krikbuzz.Live.Application.Interfaces;

public enum PasswordCheck { Failed, Valid, RehashNeeded }

public interface IPasswordService
{
    string Hash(User user, string password);
    PasswordCheck Verify(User? user, string password);
}
