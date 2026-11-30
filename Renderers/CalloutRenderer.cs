using System.Text;
using Microsoft.Extensions.Options;
using Progressive.HtmlRendering.API.Configuration;
using Progressive.HtmlRendering.API.Helpers;
using Progressive.HtmlRendering.API.Models;

namespace Progressive.HtmlRendering.API.Renderers;

public sealed class CalloutRenderer(IOptions<CorporateStyleOptions> style, ColourHelper colours)
    : ComponentRendererBase<CalloutComponent>(style, colours)
{
    private static readonly IReadOnlyList<string> PermittedColours =
        [ColourHelper.Info, ColourHelper.Success, ColourHelper.Warning, ColourHelper.Danger];

    public override string ComponentType => "callout";

    public override string Description => "Highlighted message box with optional title. Variants: info, success, warning, danger.";

    protected override void ValidateModel(CalloutComponent model, ComponentValidationContext context)
    {
        ValidateRequiredText(context, "text", model.Text);
        ValidateColour(context, "color", model.Color, PermittedColours);
    }

    protected override void Render(CalloutComponent model, RenderContext context, StringBuilder html)
    {
        var colour = Colours.Resolve(model.Color, ColourHelper.Info);

        AppendBlockStart(html);
        html.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"border-collapse:collapse;width:100%;\"><tr>")
            .Append("<td bgcolor=\"").Append(Palette.LightBackground).Append("\" style=\"background-color:").Append(Palette.LightBackground)
            .Append(";border-left:4px solid ").Append(colour.Background).Append(";padding:12px 16px;font-family:").Append(Font).Append(";\">");

        if (!string.IsNullOrWhiteSpace(model.Title))
        {
            html.Append("<div style=\"font-family:").Append(Font).Append(";font-size:").Append(Style.BaseFontSize)
                .Append("px;line-height:").Append(Style.BaseFontSize + 6).Append("px;mso-line-height-rule:exactly;font-weight:bold;color:")
                .Append(Palette.Primary).Append(";padding-bottom:4px;\">").Append(HtmlHelper.Encode(model.Title)).Append("</div>");
        }

        html.Append("<div style=\"font-family:").Append(Font).Append(";font-size:").Append(Style.BaseFontSize)
            .Append("px;line-height:").Append(Style.BaseFontSize + 7).Append("px;mso-line-height-rule:exactly;color:")
            .Append(Palette.Primary).Append(";word-wrap:break-word;\">").Append(HtmlHelper.EncodeMultiline(model.Text)).Append("</div>")
            .Append("</td></tr></table>");
        AppendBlockEnd(html);
    }
}
