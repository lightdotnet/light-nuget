using Light.Contracts;
using Light.Extensions;
using Microsoft.AspNetCore.Http;
using HttpResult = Microsoft.AspNetCore.Http.IResult; // Light.Contracts also declares an IResult

namespace Light.AspNetCore.Http;

/// <summary>
/// Minimal API response for the framework's Result envelope.
/// The HTTP status code follows the result code, and <see cref="ResultBase.RequestId"/> is set to
/// <see cref="HttpContext.TraceIdentifier"/> when the response is written.
/// </summary>
/// <remarks>
/// No response metadata is added to the endpoint; declare it with <c>.Produces&lt;T&gt;()</c> for OpenAPI.
/// </remarks>
public sealed class ApiResult(ResultBase value) : HttpResult, IStatusCodeHttpResult, IValueHttpResult<ResultBase>
{
    /// <summary>
    /// The envelope written to the response body
    /// </summary>
    public ResultBase Value { get; } = value ?? throw new ArgumentNullException(nameof(value));

    /// <summary>
    /// HTTP status code matching the result code
    /// </summary>
    public int StatusCode => (int)Value.ToHttpStatusCode();

    int? IStatusCodeHttpResult.StatusCode => StatusCode;

    /// <inheritdoc />
    public Task ExecuteAsync(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);

        Value.RequestId = httpContext.TraceIdentifier;

        // declared as object so every property of the runtime type is serialized
        return TypedResults
            .Json<object>(Value, statusCode: StatusCode)
            .ExecuteAsync(httpContext);
    }
}
