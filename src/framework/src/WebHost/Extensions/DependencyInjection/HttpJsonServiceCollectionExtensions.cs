using Light.Extensions.Json;
using Microsoft.Extensions.DependencyInjection;

namespace Light.Extensions.DependencyInjection;

public static class HttpJsonServiceCollectionExtensions
{
    /// <summary>
    /// Default Json options settings for Minimal APIs, same as <c>AddDefaultJsonOptions</c> for controllers
    /// </summary>
    public static IServiceCollection AddDefaultHttpJsonOptions(this IServiceCollection services)
    {
        return services.ConfigureHttpJsonOptions(
            options => DefaultJsonSerializerSettings.Apply(options.SerializerOptions));
    }
}
