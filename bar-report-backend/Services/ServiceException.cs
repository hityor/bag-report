namespace bar_report_backend.Services;

public sealed class ServiceException(int statusCode, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;

    public static ServiceException Invalid(string message) => new(400, message);
    public static ServiceException Forbidden() => new(403, "Недостаточно прав для этого действия.");
    public static ServiceException Missing(string message) => new(404, message);
    public static ServiceException Conflict(string message) => new(409, message);
}
