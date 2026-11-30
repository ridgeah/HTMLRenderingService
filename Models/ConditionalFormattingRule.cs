using System.Text.Json;

namespace Progressive.HtmlRendering.API.Models;

/// <summary>
/// A conditional formatting rule. The first matching rule is applied.
/// </summary>
public sealed class ConditionalFormattingRule
{
    /// <summary>Field to evaluate. Optional for column rules (defaults to the column field); required for row rules.</summary>
    public string? Field { get; set; }

    /// <summary>equals, notEquals, greaterThan, greaterThanOrEqual, lessThan, lessThanOrEqual, contains, isEmpty or isNotEmpty.</summary>
    public string? Operator { get; set; }

    public JsonElement? Value { get; set; }

    /// <summary>Corporate colour token.</summary>
    public string? Color { get; set; }

    /// <summary>fill (background colour, default) or text (text colour only).</summary>
    public string? Style { get; set; }

    public bool Bold { get; set; }
}
