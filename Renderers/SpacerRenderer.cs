using System.Text;
using Microsoft.Extensions.Options;
using Progressive.HtmlRendering.API.Configuration;
using Progressive.HtmlRendering.API.Helpers;
using Progressive.HtmlRendering.API.Models;

namespace Progressive.HtmlRendering.API.Renderers;

public sealed class SpacerRenderer(IOptions<CorporateStyleOptions> style, ColourHelper colours, IOptions<RenderingOptions> rendering)
    : ComponentRendererBase<SpacerComponent>(style, colours)
{
    private const int DefaultHeight = 20;
    private readonly RenderingOptions _options = rendering.Value;

    public override string ComponentType => "spacer";

    public override string Description => "Configurable vertical whitespace (height in pixels).";

    protected override void ValidateModel(SpacerComponent model, ComponentValidationContext context)
    {
        if (model.Height is < 1 || model.Height > _options.MaxSpacerHeight)
        {
            context.AddError("height", $"The height must be between 1 and {_options.MaxSpacerHeight} pixels.");
        }
    }

    protected override void Render(SpacerComponent model, RenderContext context, StringBuilder html)
    {
        var height = model.Height ?? DefaultHeight;
        html.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"border-collapse:collapse;width:100%;\"><tr>")
            .Append("<td height=\"").Append(height).Append("\" style=\"height:").Append(height).Append("px;font-size:0;line-height:")
            .Append(height).Append("px;mso-line-height-rule:exactly;\">&nbsp;</td></tr></table>");
    }
}
