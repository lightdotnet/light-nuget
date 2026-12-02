using Light.Contracts;

namespace Light.AspNetCore.Http;

/// <summary>
/// Minimal API counterparts of the <c>ApiControllerBase</c> and <c>ToActionResult</c> helpers
/// </summary>
public static class ApiResults
{
    /// <summary>
    /// Default success response, wrapped in the framework's Result envelope
    /// </summary>
    public static ApiResult Ok() => new(Result.Success());

    /// <summary>
    /// Default success response with data, wrapped in the framework's Result envelope.
    /// Data that already is a result is returned as-is, with the status code of its result code.
    /// </summary>
    public static ApiResult Ok<T>(T data) => new(data as ResultBase ?? Result<T>.Success(data));

    /// <summary>
    /// Return result with status code sames result code
    /// </summary>
    public static ApiResult ToApiResult(this ResultBase result) => new(result);
}
