using System.Text.Json;

namespace Progressive.HtmlRendering.API.Models;

/// <summary>
/// A fully dynamic data grid. Rows are dictionaries of JSON values; only explicitly defined columns are rendered.
/// </summary>
public sealed class GridComponent
{
    public List<GridColumn?>? Columns { get; set; }

    public List<Dictionary<string, JsonElement>?>? Rows { get; set; }

    public bool Striped { get; set; } = true;

    public bool ShowHeader { get; set; } = true;

    public string? EmptyMessage { get; set; }

    public bool ShowTotals { get; set; }

    public string? TotalsLabel { get; set; }

    /// <summary>Rules evaluated against a row field and applied to the whole row.</summary>
    public List<ConditionalFormattingRule?>? RowFormatting { get; set; }
}
