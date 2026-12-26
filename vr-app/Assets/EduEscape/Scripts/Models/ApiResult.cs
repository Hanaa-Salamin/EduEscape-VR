namespace EduEscape
{
    public enum ApiError { None, Network, ContentChanged, Rejected, Server, InvalidResponse }

    /// <summary>Either a checked value or an error with a message that can be shown to the player.</summary>
    public class ApiResult<T>
    {
        public T Value { get; private set; }
        public ApiError Error { get; private set; }
        public string Message { get; private set; }
        public bool Ok => Error == ApiError.None;

        public static ApiResult<T> Success(T value) => new ApiResult<T> { Value = value };
        public static ApiResult<T> Fail(ApiError error, string message) => new ApiResult<T> { Error = error, Message = message };
    }
}
