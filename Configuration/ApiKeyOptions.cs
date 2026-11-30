namespace Progressive.HtmlRendering.API.Configuration;

/// <summary>
/// API key authentication settings. Keys must be supplied through secure configuration
/// (environment variables, user secrets or IIS application settings) and never committed to source control.
/// </summary>
public sealed class ApiKeyOptions
{
    public const string SectionName = "ApiKeyAuthentication";

    public bool Enabled { get; set; } = true;

    public string HeaderName { get; set; } = "X-API-Key";

    public string[]? Keys { get; set; }
}
