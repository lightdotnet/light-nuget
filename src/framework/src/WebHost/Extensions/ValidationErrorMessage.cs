namespace Light.Extensions;

/// <summary>
/// Validation error message format shared by controllers and Minimal APIs
/// </summary>
internal static class ValidationErrorMessage
{
    /// <summary>
    /// Formats errors as <c>Model_prop: error1,error2|Other_prop: error1</c>
    /// </summary>
    public static string Format(IEnumerable<KeyValuePair<string, IEnumerable<string>>> errors)
        => string.Join("|", errors.Select(s => $"{s.Key}: {string.Join(",", s.Value)}"));
}
