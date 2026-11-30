using System.Text;
using Microsoft.Extensions.Options;
using Progressive.HtmlRendering.API.Configuration;
using Progressive.HtmlRendering.API.Helpers;
using Progressive.HtmlRendering.API.Models;

namespace Progressive.HtmlRendering.API.Renderers;

public sealed class ButtonRenderer(IOptions<CorporateStyleOptions> style, ColourHelper colours, IOptions<RenderingOptions> rendering)
    : ComponentRendererBase<ButtonComponent>(style, colours)
{
    private readonly RenderingOptions _options = rendering.Value;

    public override string ComponentType => "button";

    public override string Description =>
        "Email-compatible call-to-action button linking to a validated URL (permitted schemes are configurable).";

    protected override void ValidateModel(ButtonComponent model, ComponentValidationContext context)
    {
        ValidateRequiredText(context, "text", model.Text);
        ValidateColour(context, "color", model.Color);
        ValidateAlignment(context, "align", model.Align);

        if (string.IsNullOrWhiteSpace(model.Url))
        {
            context.AddError("url", "The 'url' property is required.");
        }
        else if (!HtmlHelper.IsPermittedUrl(model.Url, _options.EffectiveAllowedUrlSchemes, _options.MaxUrlLength, out _))
        {
            context.AddError("url", $"The URL must be absolute and use one of the permitted schemes: {string.Join(", ", _options.EffectiveAllowedUrlSchemes)}.");
        }
    }

    protected override void Render(ButtonComponent model, RenderContext context, StringBuilder html)
    {
        HtmlHelper.IsPermittedUrl(model.Url, _options.EffectiveAllowedUrlSchemes, _options.MaxUrlLength, out var uri);
        var colour = Colours.Resolve(model.Color, ColourHelper.Primary);
        var align = HtmlHelper.NormalizeAlignment(model.Align);
        var href = HtmlHelper.Encode(uri!.AbsoluteUri);

        AppendBlockStart(html, align);
        html.Append("<table role=\"presentation\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" align=\"").Append(align)
            .Append("\" style=\"border-collapse:separate;\"><tr>")
            .Append("<td align=\"center\" bgcolor=\"").Append(colour.Background).Append("\" style=\"background-color:").Append(colour.Background)
            .Append(";border-radius:").Append(Style.BorderRadius).Append("px;padding:12px 24px;mso-padding-alt:12px 24px;\">")
            .Append("<a href=\"").Append(href).Append("\" target=\"_blank\" rel=\"noopener noreferrer\" style=\"display:inline-block;font-family:").Append(Font)
            .Append(";font-size:").Append(Style.BaseFontSize).Append("px;line-height:").Append(Style.BaseFontSize + 6)
            .Append("px;mso-line-height-rule:exactly;font-weight:bold;color:").Append(colour.Foreground).Append(";text-decoration:none;\">")
            .Append(HtmlHelper.Encode(model.Text))
            .Append("</a></td></tr></table>");
        AppendBlockEnd(html);
    }
}
