namespace Savior.BuildingBlocks.Errors;

public sealed class AppException : Exception
{
    public AppException(int statusCode, string code, string message) : base(message)
    {
        StatusCode = statusCode;
        Code = code;
    }

    public int StatusCode { get; }
    public string Code { get; }

    public static AppException BadRequest(string code, string message) => new(400, code, message);
    public static AppException Unauthorized(string code, string message) => new(401, code, message);
    public static AppException Forbidden(string code, string message) => new(403, code, message);
    public static AppException NotFound(string code, string message) => new(404, code, message);
    public static AppException Conflict(string code, string message) => new(409, code, message);
    public static AppException Internal(string code, string message) => new(500, code, message);
    public static AppException Locked(string code, string message) => new(423, code, message);
    public static AppException TooManyRequests(string code, string message) => new(429, code, message);
    public static AppException PayloadTooLarge(string code, string message) => new(413, code, message);
    public static AppException MethodNotAllowed(string code, string message) => new(405, code, message);
}
