namespace Matrah.Domain.Common;

public enum ErrorKind
{
    Validation = 1,
    NotFound = 2,
    Conflict = 3,
    Unauthorized = 4,
    Forbidden = 5,
    Unexpected = 6
}

public sealed record DomainError(string Code, string Message, ErrorKind Kind)
{
    public static DomainError Validation(string code, string message) => new(code, message, ErrorKind.Validation);
    public static DomainError NotFound(string code, string message) => new(code, message, ErrorKind.NotFound);
    public static DomainError Conflict(string code, string message) => new(code, message, ErrorKind.Conflict);
    public static DomainError Unauthorized(string code, string message) => new(code, message, ErrorKind.Unauthorized);
    public static DomainError Forbidden(string code, string message) => new(code, message, ErrorKind.Forbidden);
}
