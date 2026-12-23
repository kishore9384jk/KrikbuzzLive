namespace Krikbuzz.Live.Application.Helpers;

public class AppException(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
    public static AppException BadRequest(string m) => new(400, m);
    public static AppException Unauthorized(string m) => new(401, m);
    public static AppException NotFound(string m) => new(404, m);
    public static AppException Conflict(string m) => new(409, m);
}
