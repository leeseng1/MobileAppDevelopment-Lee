namespace FitnessTracker.Services.Api
{
    public enum ApiStatus
    {
        Ok,

        /// <summary>401/403: no token, or the token is wrong or expired. The user must log in.</summary>
        Unauthorized,

        /// <summary>400: the API rejected the data. <see cref="ApiResult.Errors"/> says why.</summary>
        ValidationFailed,

        NotFound,

        /// <summary>409: for example a second workout of the same type on the same day.</summary>
        Conflict,

        ServerError,

        /// <summary>The API could not be reached (not running, no network, timeout).</summary>
        NetworkError
    }

    /// <summary>What happened when the app called the API. Screens show <see cref="Message"/>; they never see HTTP details.</summary>
    public class ApiResult
    {
        public ApiStatus Status { get; init; }

        /// <summary>One sentence that is safe to show to the user.</summary>
        public string Message { get; init; } = string.Empty;

        /// <summary>Field-level problems from a 400 response (already readable sentences).</summary>
        public IReadOnlyList<string> Errors { get; init; } = [];

        public bool IsSuccess => Status == ApiStatus.Ok;

        public static ApiResult Success() => new() { Status = ApiStatus.Ok };

        public static ApiResult Failure(ApiStatus status, string message, IReadOnlyList<string>? errors = null) =>
            new() { Status = status, Message = message, Errors = errors ?? [] };

        /// <summary>Message plus every field error, one per line.</summary>
        public string FullMessage => Errors.Count == 0 ? Message : string.Join(Environment.NewLine, Errors);
    }

    public sealed class ApiResult<T> : ApiResult
    {
        public T? Data { get; init; }

        public static ApiResult<T> Success(T data) => new() { Status = ApiStatus.Ok, Data = data };

        public static new ApiResult<T> Failure(ApiStatus status, string message, IReadOnlyList<string>? errors = null) =>
            new() { Status = status, Message = message, Errors = errors ?? [] };

        public static ApiResult<T> From(ApiResult failure) => Failure(failure.Status, failure.Message, failure.Errors);
    }
}
