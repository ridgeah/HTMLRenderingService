using System.Text;
using Microsoft.Extensions.Options;
using Progressive.HtmlRendering.API.Configuration;
using Progressive.HtmlRendering.API.Helpers;
using Progressive.HtmlRendering.API.Models;

namespace Progressive.HtmlRendering.API.Renderers;

public sealed class DividerRenderer(IOptions<CorporateStyleOptions> style, ColourHelper colours)
    : ComponentRendererBase<DividerComponent>(style, colours)
{
    public override string ComponentType => "divider";

    public override string Description => "Horizontal divider line. Uses the corporate border colour unless a colour token is supplied.";

    protected override void ValidateModel(DividerComponent model, ComponentValidationContext context) =>
        ValidateColour(context, "color", model.Color);

    protected override void Render(DividerComponent model, RenderContext context, StringBuilder html)
    {
        var colour = model.Color is null ? Palette.Border : Colours.Resolve(model.Color, ColourHelper.Neutral).Background;

        AppendBlockStart(html);
        html.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"border-collapse:collapse;width:100%;\"><tr>")
            .Append("<td height=\"1\" bgcolor=\"").Append(colour).Append("\" style=\"height:1px;background-color:").Append(colour)
            .Append(";font-size:0;line-height:0;mso-line-height-rule:exactly;\">&nbsp;</td></tr></table>");
        AppendBlockEnd(html);
    }
}
