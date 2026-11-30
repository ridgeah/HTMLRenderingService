namespace Progressive.HtmlRendering.API.Services;

public sealed class HtmlRenderValidationException(IDictionary<string, string[]> errors)
    : Exception("The render request is invalid.")
{
    public IDictionary<string, string[]> Errors { get; } = errors;
}
