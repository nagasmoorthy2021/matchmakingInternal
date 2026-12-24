namespace MatchMaking.Api;

public sealed record ErrorEnvelope(string Code, string Message, object? Details = null);
public sealed record ErrorResponse(ErrorEnvelope Error);

public abstract class AppException : Exception
{
    protected AppException(string code, string message, int statusCode, object? details = null)
        : base(message) { Code = code; StatusCode = statusCode; Details = details; }
    public string Code { get; }
    public int StatusCode { get; }
    public object? Details { get; }
}

public sealed class ValidationAppException(object? details) : AppException("VALIDATION_ERROR", "One or more fields are invalid.", 422, details);
public sealed class UnauthorizedException() : AppException("UNAUTHORIZED", "Authentication is required.", 401);
public sealed class ForbiddenException() : AppException("FORBIDDEN", "You do not have permission.", 403);
public sealed class NotFoundException() : AppException("NOT_FOUND", "The requested resource was not found.", 404);
public sealed class ConflictException(string message) : AppException("CONFLICT", message, 409);
public sealed class ServiceUnavailableException() : AppException("SERVICE_UNAVAILABLE", "A required service is unavailable.", 503);
