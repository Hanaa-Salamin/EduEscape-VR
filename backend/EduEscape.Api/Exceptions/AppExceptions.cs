namespace EduEscape.Api.Exceptions;

public abstract class AppException : Exception
{
    public int StatusCode { get; }
    public string Code { get; }
    protected AppException(int statusCode, string code, string message) : base(message)
    {
        StatusCode = statusCode;
        Code = code;
    }
}

public class ValidationAppException(string code, string message) : AppException(400, code, message);
public class UnauthorizedAppException(string code, string message) : AppException(401, code, message);
public class NotFoundException(string message) : AppException(404, "NOT_FOUND", message);
public class ConflictAppException(string code, string message) : AppException(409, code, message);
