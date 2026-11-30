using System.Text;
using Microsoft.Extensions.Options;
using Progressive.HtmlRendering.API.Configuration;
using Progressive.HtmlRendering.API.Helpers;
using Progressive.HtmlRendering.API.Models;

namespace Progressive.HtmlRendering.API.Renderers;

public sealed class KpiRenderer(IOptions<CorporateStyleOptions> style, ColourHelper colours, FormattingHelper formatting, IOptions<RenderingOptions> rendering)
    : ComponentRendererBase<KpiComponent>(style, colours)
{
    private readonly RenderingOptions _limits = rendering.Value;

    public override string ComponentType => "kpi";

    public override string Description => "A row of KPI cards with labels, values and colour tokens. Card widths are distributed automatically.";

    protected override void ValidateModel(KpiComponent model, ComponentValidationContext context)
    {
        if (model.Items is null || model.Items.Count == 0)
        {
            context.AddError("items", "At least one KPI item is required.");
            return;
        }

        if (model.Items.Count > _limits.MaxKpiItemsPerSection)
        {
            context.AddError("items", $"A KPI section may contain at most {_limits.MaxKpiItemsPerSection} items.");
        }

        for (var i = 0; i < model.Items.Count; i++)
        {
            var item = model.Items[i];
            if (item is null)
            {
                context.AddError($"items[{i}]", "KPI item cannot be null.");
                continue;
            }

            ValidateRequiredText(context, $"items[{i}].label", item.Label);
            ValidateColour(context, $"items[{i}].color", item.Color);
            if (item.Format is not null && !FormattingHelper.IsNumberFormat(item.Format))
            {
                context.AddError($"items[{i}].format", $"Invalid numeric format '{item.Format}'.");
            }
        }
    }

    protected override void Render(KpiComponent model, RenderContext context, StringBuilder html)
    {
        var items = model.Items!.OfType<KpiItem>().ToList();
        var width = 100 / items.Count;

        AppendBlockStart(html);
        html.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"border-collapse:collapse;width:100%;table-layout:fixed;\"><tr>");

        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var colour = Colours.Resolve(item.Color, ColourHelper.Primary);
            var left = i == 0 ? 0 : 4;
            var right = i == items.Count - 1 ? 0 : 4;
            var value = formatting.FormatValue(item.Value, null, item.Format, "-");

            html.Append("<td width=\"").Append(width).Append("%\" valign=\"top\" style=\"width:").Append(width).Append("%;padding:0 ")
                .Append(right).Append("px 0 ").Append(left).Append("px;\">")
                .Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"border-collapse:collapse;width:100%;\"><tr>")
                .Append("<td align=\"center\" bgcolor=\"").Append(colour.Background).Append("\" style=\"background-color:").Append(colour.Background)
                .Append(";padding:14px 8px;text-align:center;border-radius:").Append(Style.BorderRadius).Append("px;font-family:").Append(Font).Append(";\">")
                .Append("<div style=\"font-family:").Append(Font).Append(";font-size:").Append(Style.KpiValueFontSize).Append("px;line-height:")
                .Append(Style.KpiValueFontSize + 6).Append("px;mso-line-height-rule:exactly;font-weight:bold;color:").Append(colour.Foreground).Append(";\">")
                .Append(HtmlHelper.Encode(value)).Append("</div>")
                .Append("<div style=\"font-family:").Append(Font).Append(";font-size:").Append(Style.SmallFontSize).Append("px;line-height:")
                .Append(Style.SmallFontSize + 6).Append("px;mso-line-height-rule:exactly;color:").Append(colour.Foreground)
                .Append(";padding-top:4px;word-wrap:break-word;\">").Append(HtmlHelper.Encode(item.Label)).Append("</div>")
                .Append("</td></tr></table></td>");
        }

        html.Append("</tr></table>");
        AppendBlockEnd(html);
    }
}
