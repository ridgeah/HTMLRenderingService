using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Progressive.HtmlRendering.API.Configuration;
using Progressive.HtmlRendering.API.Helpers;
using Progressive.HtmlRendering.API.Models;

namespace Progressive.HtmlRendering.API.Renderers;

/// <summary>
/// Renders a dynamic data grid. Only columns explicitly defined in the columns array are rendered,
/// in the order supplied. Row values are mapped by field name (case-insensitive).
/// </summary>
public sealed class GridRenderer(IOptions<CorporateStyleOptions> style, ColourHelper colours, FormattingHelper formatting, IOptions<RenderingOptions> rendering)
    : ComponentRendererBase<GridComponent>(style, colours)
{
    private const string DefaultEmptyMessage = "No records to display.";
    private const string DefaultTotalsLabel = "Total";
    private static readonly IReadOnlyList<string> RuleStyles = ["fill", "text"];

    private readonly RenderingOptions _limits = rendering.Value;

    public override string ComponentType => "grid";

    public override string Description =>
        "Dynamic data grid with explicit columns, field mapping, alignment, widths, formatting, striping, totals, empty-state message and conditional formatting.";

    protected override void ValidateModel(GridComponent model, ComponentValidationContext context)
    {
        if (model.Columns is null || model.Columns.Count == 0)
        {
            context.AddError("columns", "At least one column is required.");
        }
        else
        {
            if (model.Columns.Count > _limits.MaxGridColumns)
            {
                context.AddError("columns", $"A grid may contain at most {_limits.MaxGridColumns} columns.");
            }

            for (var i = 0; i < model.Columns.Count; i++)
            {
                ValidateColumn(model.Columns[i], $"columns[{i}]", context);
            }

            if (model.ShowTotals && !model.Columns.Any(c => !string.IsNullOrWhiteSpace(c?.Total)))
            {
                context.AddError("showTotals", "A totals row requires at least one column with a 'total' aggregate.");
            }
        }

        if (model.Rows is { Count: var rowCount } && rowCount > _limits.MaxGridRows)
        {
            context.AddError("rows", $"A grid may contain at most {_limits.MaxGridRows} rows.");
        }

        ValidateRules(model.RowFormatting, "rowFormatting", requireField: true, context);
    }

    protected override void Render(GridComponent model, RenderContext context, StringBuilder html)
    {
        var columns = model.Columns!.OfType<GridColumn>().ToList();
        var rows = (model.Rows ?? []).Select(NormalizeRow).ToList();

        AppendBlockStart(html);
        html.Append("<table width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"border-collapse:collapse;width:100%;border:1px solid ")
            .Append(Palette.Border).Append(";\">");

        if (model.ShowHeader)
        {
            RenderHeaderRow(columns, html);
        }

        if (rows.Count == 0)
        {
            html.Append("<tr><td colspan=\"").Append(columns.Count).Append("\" align=\"center\" style=\"padding:16px ").Append(Style.CellPadding)
                .Append("px;text-align:center;font-family:").Append(Font).Append(";font-size:").Append(Style.GridFontSize)
                .Append("px;font-style:italic;color:").Append(Palette.Primary).Append(";\">")
                .Append(HtmlHelper.Encode(string.IsNullOrWhiteSpace(model.EmptyMessage) ? DefaultEmptyMessage : model.EmptyMessage))
                .Append("</td></tr>");
        }

        for (var r = 0; r < rows.Count; r++)
        {
            RenderDataRow(model, columns, rows[r], r, html);
        }

        if (model.ShowTotals && rows.Count > 0)
        {
            RenderTotalsRow(model, columns, rows, html);
        }

        html.Append("</table>");
        AppendBlockEnd(html);
    }

    private void ValidateColumn(GridColumn? column, string path, ComponentValidationContext context)
    {
        if (column is null)
        {
            context.AddError(path, "Column cannot be null.");
            return;
        }

        ValidateRequiredText(context, $"{path}.field", column.Field);
        ValidateAlignment(context, $"{path}.align", column.Align);

        if (!HtmlHelper.TryNormalizeWidth(column.Width, out _))
        {
            context.AddError($"{path}.width", "The width must be a percentage (1-100%) or a pixel value (e.g. 120 or 120px).");
        }

        if (column.DataType is not null && !FormattingHelper.IsSupported(FormattingHelper.SupportedDataTypes, column.DataType))
        {
            context.AddError($"{path}.dataType", $"Invalid data type '{column.DataType}'. Permitted values: {string.Join(", ", FormattingHelper.SupportedDataTypes)}.");
        }

        if (column.Format is not null)
        {
            var dataType = column.DataType?.Trim().ToLowerInvariant();
            var valid = dataType switch
            {
                "number" => FormattingHelper.IsNumberFormat(column.Format),
                "date" => FormattingHelper.IsDateFormat(column.Format),
                "string" or "boolean" => false,
                _ => FormattingHelper.IsNumberFormat(column.Format) || FormattingHelper.IsDateFormat(column.Format)
            };

            if (!valid)
            {
                context.AddError($"{path}.format", $"Invalid or unsupported format '{column.Format}' for data type '{column.DataType ?? "auto"}'.");
            }
        }

        if (column.Total is not null && !FormattingHelper.IsSupported(FormattingHelper.SupportedAggregates, column.Total))
        {
            context.AddError($"{path}.total", $"Invalid total '{column.Total}'. Permitted values: {string.Join(", ", FormattingHelper.SupportedAggregates)}.");
        }

        ValidateRules(column.ConditionalFormatting, $"{path}.conditionalFormatting", requireField: false, context);
    }

    private void ValidateRules(List<ConditionalFormattingRule?>? rules, string path, bool requireField, ComponentValidationContext context)
    {
        if (rules is null)
        {
            return;
        }

        if (rules.Count > _limits.MaxConditionalFormattingRules)
        {
            context.AddError(path, $"At most {_limits.MaxConditionalFormattingRules} conditional formatting rules are permitted.");
        }

        for (var i = 0; i < rules.Count; i++)
        {
            var rule = rules[i];
            var rulePath = $"{path}[{i}]";
            if (rule is null)
            {
                context.AddError(rulePath, "Rule cannot be null.");
                continue;
            }

            if (requireField)
            {
                ValidateRequiredText(context, $"{rulePath}.field", rule.Field);
            }

            if (!FormattingHelper.IsSupported(FormattingHelper.SupportedOperators, rule.Operator))
            {
                context.AddError($"{rulePath}.operator", $"Invalid operator '{rule.Operator}'. Permitted values: {string.Join(", ", FormattingHelper.SupportedOperators)}.");
            }
            else if (rule.Value is null && rule.Operator!.Trim().ToLowerInvariant() is not ("isempty" or "isnotempty"))
            {
                context.AddError($"{rulePath}.value", "A comparison value is required for this operator.");
            }

            if (rule.Color is null)
            {
                if (!rule.Bold)
                {
                    context.AddError($"{rulePath}.color", "A rule must specify a colour token and/or bold.");
                }
            }
            else
            {
                ValidateColour(context, $"{rulePath}.color", rule.Color);
            }

            if (rule.Style is not null && !FormattingHelper.IsSupported(RuleStyles, rule.Style))
            {
                context.AddError($"{rulePath}.style", "Invalid style. Permitted values: fill, text.");
            }
        }
    }

    private void RenderHeaderRow(List<GridColumn> columns, StringBuilder html)
    {
        html.Append("<tr>");
        foreach (var column in columns)
        {
            var align = HtmlHelper.NormalizeAlignment(column.Align);
            html.Append("<th align=\"").Append(align).Append('"');
            AppendWidth(column, html);
            html.Append(" bgcolor=\"").Append(Palette.Primary).Append("\" style=\"background-color:").Append(Palette.Primary)
                .Append(";color:").Append(Palette.White).Append(";font-family:").Append(Font).Append(";font-size:").Append(Style.SmallFontSize)
                .Append("px;line-height:").Append(Style.SmallFontSize + 4).Append("px;mso-line-height-rule:exactly;font-weight:bold;text-align:").Append(align)
                .Append(";padding:").Append(Style.CellPadding).Append("px;border:1px solid ").Append(Palette.Primary).Append(";\">")
                .Append(HtmlHelper.Encode(string.IsNullOrWhiteSpace(column.Title) ? column.Field : column.Title))
                .Append("</th>");
        }

        html.Append("</tr>");
    }

    private void RenderDataRow(GridComponent model, List<GridColumn> columns, Dictionary<string, JsonElement> row, int index, StringBuilder html)
    {
        var rowBackground = model.Striped && index % 2 == 1 ? Palette.LightBackground : Palette.White;
        string? rowForeground = null;
        var rowBold = false;

        var rowRule = FindMatchingRule(model.RowFormatting, row, null);
        if (rowRule is not null)
        {
            ApplyRule(rowRule, ref rowBackground, ref rowForeground, ref rowBold);
        }

        html.Append("<tr>");
        foreach (var column in columns)
        {
            var background = rowBackground;
            var foreground = rowForeground;
            var bold = rowBold || column.Bold;

            row.TryGetValue(column.Field!, out var cell);
            JsonElement? value = row.ContainsKey(column.Field!) ? cell : null;

            var cellRule = FindMatchingRule(column.ConditionalFormatting, row, column.Field);
            if (cellRule is not null)
            {
                ApplyRule(cellRule, ref background, ref foreground, ref bold);
            }

            var text = formatting.FormatValue(value, column.DataType, column.Format, column.NullText, column.TrueText, column.FalseText);
            AppendCell(column, background, foreground ?? Palette.Primary, bold, text, null, html);
        }

        html.Append("</tr>");
    }

    private void RenderTotalsRow(GridComponent model, List<GridColumn> columns, List<Dictionary<string, JsonElement>> rows, StringBuilder html)
    {
        var topBorder = $"border-top:2px solid {Palette.Primary};";
        html.Append("<tr>");
        for (var i = 0; i < columns.Count; i++)
        {
            var column = columns[i];
            var text = string.IsNullOrWhiteSpace(column.Total)
                ? (i == 0 ? (string.IsNullOrWhiteSpace(model.TotalsLabel) ? DefaultTotalsLabel : model.TotalsLabel) : string.Empty)
                : CalculateTotal(column, rows);

            AppendCell(column, Palette.LightBackground, Palette.Primary, true, text, topBorder, html);
        }

        html.Append("</tr>");
    }

    private string CalculateTotal(GridColumn column, List<Dictionary<string, JsonElement>> rows)
    {
        var values = rows.Select(r => r.TryGetValue(column.Field!, out var v) ? (JsonElement?)v : null).ToList();
        var aggregate = column.Total!.Trim().ToLowerInvariant();

        if (aggregate == "count")
        {
            return formatting.FormatNumber(values.Count(v => !FormattingHelper.IsEmpty(v)), "N0");
        }

        var numbers = new List<decimal>();
        foreach (var value in values)
        {
            if (formatting.TryGetDecimal(value, out var number))
            {
                numbers.Add(number);
            }
        }

        if (numbers.Count == 0)
        {
            return string.Empty;
        }

        var result = aggregate switch
        {
            "sum" => numbers.Sum(),
            "average" => Math.Round(numbers.Average(), 2),
            "min" => numbers.Min(),
            _ => numbers.Max()
        };

        return formatting.FormatNumber(result, FormattingHelper.IsNumberFormat(column.Format) ? column.Format : null);
    }

    private void AppendCell(GridColumn column, string background, string foreground, bool bold, string text, string? extraStyle, StringBuilder html)
    {
        var align = HtmlHelper.NormalizeAlignment(column.Align);
        html.Append("<td align=\"").Append(align).Append("\" valign=\"top\"");
        AppendWidth(column, html);
        html.Append(" bgcolor=\"").Append(background).Append("\" style=\"background-color:").Append(background)
            .Append(";color:").Append(foreground).Append(";font-family:").Append(Font).Append(";font-size:").Append(Style.GridFontSize)
            .Append("px;line-height:").Append(Style.GridFontSize + 5).Append("px;mso-line-height-rule:exactly;font-weight:").Append(bold ? "bold" : "normal")
            .Append(";text-align:").Append(align).Append(";padding:").Append(Style.CellPadding).Append("px;border-bottom:1px solid ")
            .Append(Palette.Border).Append(";word-wrap:break-word;word-break:break-word;").Append(extraStyle).Append("\">")
            .Append(text.Length == 0 ? "&nbsp;" : HtmlHelper.Encode(text))
            .Append("</td>");
    }

    private static void AppendWidth(GridColumn column, StringBuilder html)
    {
        if (HtmlHelper.TryNormalizeWidth(column.Width, out var width) && width is not null)
        {
            html.Append(" width=\"").Append(width).Append('"');
        }
    }

    private ConditionalFormattingRule? FindMatchingRule(List<ConditionalFormattingRule?>? rules, Dictionary<string, JsonElement> row, string? defaultField)
    {
        if (rules is null)
        {
            return null;
        }

        foreach (var rule in rules)
        {
            if (rule is null)
            {
                continue;
            }

            var field = string.IsNullOrWhiteSpace(rule.Field) ? defaultField : rule.Field;
            JsonElement? value = field is not null && row.TryGetValue(field, out var v) ? v : null;
            if (formatting.Evaluate(rule, value))
            {
                return rule;
            }
        }

        return null;
    }

    private void ApplyRule(ConditionalFormattingRule rule, ref string background, ref string? foreground, ref bool bold)
    {
        bold |= rule.Bold;
        if (rule.Color is null)
        {
            return;
        }

        var colour = Colours.Resolve(rule.Color, ColourHelper.Neutral);
        if (string.Equals(rule.Style?.Trim(), "text", StringComparison.OrdinalIgnoreCase))
        {
            foreground = colour.Background;
        }
        else
        {
            background = colour.Background;
            foreground = colour.Foreground;
        }
    }

    private static Dictionary<string, JsonElement> NormalizeRow(Dictionary<string, JsonElement>? row)
    {
        var normalized = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
        if (row is not null)
        {
            foreach (var (key, value) in row)
            {
                normalized.TryAdd(key, value);
            }
        }

        return normalized;
    }
}
