namespace Progressive.HtmlRendering.API.Models;

/// <summary>
/// Defines a single grid column and how its field values are mapped and formatted.
/// </summary>
public sealed class GridColumn
{
    public string? Field { get; set; }

    public string? Title { get; set; }

    public string? Align { get; set; }

    public string? Width { get; set; }

    public bool Bold { get; set; }

    /// <summary>auto (default), string, number, date or boolean.</summary>
    public string? DataType { get; set; }

    /// <summary>A permitted .NET numeric (e.g. N2, C2, P1, #,##0.00) or date (e.g. dd/MM/yyyy) format string.</summary>
    public string? Format { get; set; }

    public string? NullText { get; set; }

    public string? TrueText { get; set; }

    public string? FalseText { get; set; }

    /// <summary>Totals aggregate: sum, average, count, min or max.</summary>
    public string? Total { get; set; }

    public List<ConditionalFormattingRule?>? ConditionalFormatting { get; set; }
}
