using System.Text;
using Microsoft.Extensions.Options;
using Progressive.HtmlRendering.API.Configuration;
using Progressive.HtmlRendering.API.Helpers;
using Progressive.HtmlRendering.API.Models;

namespace Progressive.HtmlRendering.API.Renderers;

public sealed class HeadingRenderer(IOptions<CorporateStyleOptions> style, ColourHelper colours)
    : ComponentRendererBase<HeadingComponent>(style, colours)
{
    public override string ComponentType => "heading";

    public override string Description =>
        "Section heading bar. Black background with white text by default; supports corporate colour tokens.";

    protected override void ValidateModel(HeadingComponent model, ComponentValidationContext context)
    {
        ValidateRequiredText(context, "text", model.Text);
        ValidateColour(context, "color", model.Color);
    }

    protected override void Render(HeadingComponent model, RenderContext context, StringBuilder html)
    {
        var colour = Colours.Resolve(model.Color, ColourHelper.Black);

        AppendBlockStart(html);
        html.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"border-collapse:collapse;width:100%;\"><tr>")
            .Append("<td bgcolor=\"").Append(colour.Background).Append("\" style=\"background-color:").Append(colour.Background)
            .Append(";color:").Append(colour.Foreground).Append(";font-family:").Append(Font).Append(";font-size:").Append(Style.HeadingFontSize)
            .Append("px;line-height:").Append(Style.HeadingFontSize + 6).Append("px;mso-line-height-rule:exactly;font-weight:bold;padding:10px 12px;\">")
            .Append(HtmlHelper.Encode(model.Text))
            .Append("</td></tr></table>");
        AppendBlockEnd(html);
    }
}
