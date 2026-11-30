namespace Progressive.HtmlRendering.API.Configuration;

/// <summary>
/// Request limits, culture and security settings applied by the rendering engine.
/// </summary>
public sealed class RenderingOptions
{
    public const string SectionName = "Rendering";

    public static readonly IReadOnlyList<string> DefaultAllowedUrlSchemes = ["https", "http", "mailto"];

    public long MaxRequestBodySizeBytes { get; set; } = 1_048_576;

    public int MaxComponents { get; set; } = 100;

    public int MaxGridColumns { get; set; } = 30;

    public int MaxGridRows { get; set; } = 1000;

    public int MaxKpiItemsPerSection { get; set; } = 6;

    public int MaxConditionalFormattingRules { get; set; } = 20;

    public int MaxSpacerHeight { get; set; } = 200;

    public int MaxUrlLength { get; set; } = 2048;

    public string CultureName { get; set; } = "en-GB";

    public string TimeZoneId { get; set; } = "GMT Standard Time";

    public string GeneratedDateTimeFormat { get; set; } = "dd/MM/yyyy HH:mm";

    public string DefaultDateFormat { get; set; } = "dd/MM/yyyy";

    public string[]? AllowedUrlSchemes { get; set; }

    public IReadOnlyList<string> EffectiveAllowedUrlSchemes =>
        AllowedUrlSchemes is { Length: > 0 } ? AllowedUrlSchemes : DefaultAllowedUrlSchemes;

    public bool IsValid() =>
        MaxRequestBodySizeBytes > 0
        && MaxComponents > 0
        && MaxGridColumns > 0
        && MaxGridRows > 0
        && MaxKpiItemsPerSection > 0
        && MaxConditionalFormattingRules >= 0
        && MaxSpacerHeight > 0
        && MaxUrlLength > 0;
}
