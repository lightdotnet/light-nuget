using Light.AspNetCore.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Light.Extensions.DependencyInjection;

public static class HttpValidationServiceCollectionExtensions
{
    /// <summary>
    /// Custom validation problem response for Minimal APIs, same as <c>AddInvalidModelStateHandler</c>
    /// for controllers
    /// </summary>
    /// <remarks>
    /// This doesn't enable validation: the application must also call <c>AddValidation()</c>, whose source
    /// generator only sees the endpoints of the project that calls it.
    /// </remarks>
    public static IServiceCollection AddMinimalApiValidationHandler(this IServiceCollection services)
    {
        services.AddProblemDetails();

        if (!services.Any(d => d.ImplementationType == typeof(ValidationProblemResultWriter)))
        {
            // the first writer that can write wins, and the default one may already be registered
            services.Insert(0, ServiceDescriptor.Singleton<IProblemDetailsWriter, ValidationProblemResultWriter>());
        }

        return services;
    }
}
