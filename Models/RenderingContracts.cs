namespace Progressive.HtmlRendering.API.Models;

/// <summary>
/// Collects validation errors keyed by JSON property path, compatible with ValidationProblemDetails.
/// </summary>
public sealed class ValidationErrorCollection
{
    private readonly Dictionary<string, List<string>> _errors = new(StringComparer.Ordinal);

    public bool HasErrors => _errors.Count > 0;

    public void Add(string key, string message)
    {
        if (!_errors.TryGetValue(key, out var messages))
        {
            messages = [];
            _errors[key] = messages;
        }

        messages.Add(message);
    }

    public IDictionary<string, string[]> ToDictionary() =>
        _errors.ToDictionary(e => e.Key, e => e.Value.ToArray(), StringComparer.Ordinal);
}

/// <summary>
/// Validation scope for a single component within a request.
/// </summary>
public sealed class ComponentValidationContext(HtmlRenderRequest request, ValidationErrorCollection errors, string path)
{
    public HtmlRenderRequest Request { get; } = request;

    public string Path { get; } = path;

    public void AddError(string property, string message) =>
        errors.Add(string.IsNullOrEmpty(property) ? Path : $"{Path}.{property}", message);
}

/// <summary>
/// Per-request rendering context shared with every renderer.
/// </summary>
public sealed record RenderContext(HtmlRenderRequest Request, DateTimeOffset GeneratedAt, string FormattedGeneratedAt);

public sealed record ComponentDescriptor(string Type, string Description);

public sealed record ColourTokenDescriptor(string Token, string Background, string Foreground);

public enum RenderRegion
{
    Body,
    Footer
}
