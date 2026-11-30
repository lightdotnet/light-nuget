using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Light.Extensions.Json;

/// <summary>
/// Default Json settings shared by controllers and Minimal APIs
/// </summary>
internal static class DefaultJsonSerializerSettings
{
    public static void Apply(JsonSerializerOptions options)
    {
        options.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.PropertyNameCaseInsensitive = true;
        options.Converters.Add(new JsonStringEnumConverter());

        // base-class properties first, via contract metadata (keeps [JsonIgnore], [JsonPropertyName], ...)
        options.TypeInfoResolver =
            (options.TypeInfoResolver ?? new DefaultJsonTypeInfoResolver())
            .WithAddedModifier(JsonPropertyOrderModifiers.BaseFirst);
    }
}
