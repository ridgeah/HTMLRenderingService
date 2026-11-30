using System.Text;
using Microsoft.Extensions.Options;
using Progressive.HtmlRendering.API.Configuration;
using Progressive.HtmlRendering.API.Helpers;
using Progressive.HtmlRendering.API.Models;

namespace Progressive.HtmlRendering.API.Renderers;

public sealed class FooterRenderer(IOptions<CorporateStyleOptions> style, ColourHelper colours)
    : ComponentRendererBase<FooterComponent>(style, colours)
{
    public const string Type = "footer";

    public override string ComponentType => Type;

    public override string Description =>
        "Corporate footer with Progressive Technology branding, automated notification disclaimer and optional generation date. Added automatically when showFooter is true.";

    public override RenderRegion Region => RenderRegion.Footer;

    protected override void Render(FooterComponent model, RenderContext context, StringBuilder html)
    {
        var hasHeader = !string.IsNullOrWhiteSpace(context.Request.Title) || !string.IsNullOrWhiteSpace(context.Request.Subtitle);
        var showDate = model.ShowDate ?? (context.Request.ShowDate && !hasHeader);
        var textStyle = $"font-family:{Font};font-size:{Style.SmallFontSize}px;line-height:{Style.SmallFontSize + 6}px;mso-line-height-rule:exactly;color:{Palette.Primary};";

        html.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"border-collapse:collapse;width:100%;\"><tr>")
            .Append("<td align=\"center\" style=\"padding:").Append(Style.ContentPadding).Append("px ").Append(Style.ContentPadding)
            .Append("px;text-align:center;").Append(textStyle).Append("\">")
            .Append("<div style=\"").Append(textStyle).Append("font-weight:bold;\">").Append(HtmlHelper.Encode(Style.CompanyName)).Append("</div>")
            .Append("<div style=\"").Append(textStyle).Append("padding-top:4px;\">").Append(HtmlHelper.Encode(Style.FooterDisclaimer)).Append("</div>");

        if (showDate)
        {
            html.Append("<div style=\"").Append(textStyle).Append("padding-top:4px;\">Generated: ")
                .Append(HtmlHelper.Encode(context.FormattedGeneratedAt)).Append("</div>");
        }

        html.Append("</td></tr></table>");
    }
}
