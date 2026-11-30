using System.Text.Json;

namespace Progressive.HtmlRendering.API.Models;

/// <summary>
/// A single KPI card.
/// </summary>
public sealed class KpiItem
{
    public string? Label { get; set; }

    public JsonElement? Value { get; set; }

    public string? Color { get; set; }

    public string? Format { get; set; }
}

/// <summary>
/// A KPI section containing one or more cards distributed evenly across the content width.
/// </summary>
public sealed class KpiComponent
{
    public List<KpiItem?>? Items { get; set; }
}
