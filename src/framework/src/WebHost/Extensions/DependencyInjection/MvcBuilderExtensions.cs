using Light.AspNetCore.Mvc;
using Light.Contracts;
using Light.Extensions;
using Light.Extensions.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Mime;

namespace Light.Extensions.DependencyInjection;

public static class MvcBuilderExtensions
{
    /// <summary>
    /// Add controllers with lowercase name
    /// </summary>
    public static IMvcBuilder AddLowercaseControllers(this IServiceCollection services)
    {
        return services.AddControllers(options =>
        {
            options.Conventions.Add(new LowercaseControllerNameConvention());
        });
    }

    /// <summary>
    /// Add controllers with a custom controller-name convention.
    /// </summary>
    /// <remarks>
    /// The given <paramref name="controllerModelConvention"/> <b>replaces</b> the built-in lowercase
    /// convention (it is not added in addition to it), so pass a convention that produces the
    /// controller names you want.
    /// </remarks>
    /// <param name="services"></param>
    /// <param name="controllerModelConvention">Convention applied instead of the default lowercase convention.</param>
    /// <returns></returns>
    public static IMvcBuilder AddLowercaseControllers(this IServiceCollection services, IControllerModelConvention controllerModelConvention)
    {
        return services.AddControllers(options =>
        {
            options.Conventions.Add(controllerModelConvention);
        });
    }

    /// <summary>
    /// Default Json options settings for controllers
    /// </summary>
    public static IMvcBuilder AddDefaultJsonOptions(this IMvcBuilder builder)
    {
        return builder.AddJsonOptions(
            options => DefaultJsonSerializerSettings.Apply(options.JsonSerializerOptions));
    }

    /// <summary>
    /// Custom Invalid Model State Response
    /// </summary>
    public static IMvcBuilder AddInvalidModelStateHandler(this IMvcBuilder builder)
    {
        return builder.ConfigureApiBehaviorOptions(options =>
        {
            // custom Invalid model state response
            options.InvalidModelStateResponseFactory = context =>
            {
                var errors = context.ModelState
                    .ToDictionary(k => k.Key, v => v.Value!.Errors.Select(s => s.ErrorMessage));

                var apiError = new Result
                {
                    Code = ResultCode.BadRequest,
                    Message = ValidationErrorMessage.Format(errors)
                };

                var result = new ObjectResult(apiError)
                {
                    StatusCode = (int)apiError.ToHttpStatusCode()
                };
                result.ContentTypes.Add(MediaTypeNames.Application.Json);

                return result;
            };
        });
    }
}