using Light.Contracts;
using Light.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Controllers;

namespace Light.AspNetCore.Http;

/// <summary>
/// Writes validation problems of non-controller endpoints as the framework's Result envelope.
/// Controllers are left to <c>AddInvalidModelStateHandler</c>.
/// </summary>
internal sealed class ValidationProblemResultWriter : IProblemDetailsWriter
{
    public bool CanWrite(ProblemDetailsContext context) =>
        context.ProblemDetails is HttpValidationProblemDetails
        // other status codes (e.g. a custom 422) keep their ProblemDetails body
        && context.HttpContext.Response.StatusCode == StatusCodes.Status400BadRequest
        && context.HttpContext.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>() is null;

    public ValueTask WriteAsync(ProblemDetailsContext context)
    {
        var problem = (HttpValidationProblemDetails)context.ProblemDetails;

        var result = new Result
        {
            Code = ResultCode.BadRequest,
            Message = ValidationErrorMessage.Format(
                problem.Errors.Select(s => KeyValuePair.Create(s.Key, s.Value.AsEnumerable())))
        };

        return new ValueTask(result.ToApiResult().ExecuteAsync(context.HttpContext));
    }
}
