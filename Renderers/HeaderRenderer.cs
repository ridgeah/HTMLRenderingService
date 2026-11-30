using System.Text;
using Microsoft.Extensions.Options;
using Progressive.HtmlRendering.API.Configuration;
using Progressive.HtmlRendering.API.Helpers;
using Progressive.HtmlRendering.API.Models;

namespace Progressive.HtmlRendering.API.Renderers;

public sealed class HeaderRenderer(IOptions<CorporateStyleOptions> style, ColourHelper colours)
    : ComponentRendererBase<HeaderComponent>(style, colours)
{
    public const string Type = "header";

    public override string ComponentType => Type;

    public override string Description =>
        "Document banner with title, optional subtitle and optional report date. Added automatically when the request title or subtitle is supplied.";

    protected override void ValidateModel(HeaderComponent model, ComponentValidationContext context)
    {
        if (string.IsNullOrWhiteSpace(model.Title ?? context.Request.Title))
        {
            context.AddError("title", "A header requires a title on the component or the request.");
        }

        ValidateColour(context, "color", model.Color);
    }

    protected override void Render(HeaderComponent model, RenderContext context, StringBuilder html)
    {
        var colour = Colours.Resolve(model.Color, ColourHelper.Primary);
        var title = model.Title ?? context.Request.Title;
        var subtitle = model.Subtitle ?? context.Request.Subtitle;
        var showDate = model.ShowDate ?? context.Request.ShowDate;

        html.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"border-collapse:collapse;width:100%;\">")
            .Append("<tr><td bgcolor=\"").Append(colour.Background).Append("\" style=\"background-color:").Append(colour.Background)
            .Append(";padding:").Append(Style.ContentPadding).Append("px;font-family:").Append(Font).Append(";\">");

        if (!string.IsNullOrWhiteSpace(title))
        {
            html.Append("<div style=\"margin:0;font-family:").Append(Font).Append(";font-size:").Append(Style.TitleFontSize)
                .Append("px;line-height:").Append(Style.TitleFontSize + 6).Append("px;mso-line-height-rule:exactly;font-weight:bold;color:")
                .Append(colour.Foreground).Append(";\">").Append(HtmlHelper.Encode(title)).Append("</div>");
        }

        if (!string.IsNullOrWhiteSpace(subtitle))
        {
            html.Append("<div style=\"margin:4px 0 0 0;font-family:").Append(Font).Append(";font-size:").Append(Style.SubtitleFontSize)
                .Append("px;line-height:").Append(Style.SubtitleFontSize + 6).Append("px;mso-line-height-rule:exactly;color:")
                .Append(colour.Foreground).Append(";\">").Append(HtmlHelper.Encode(subtitle)).Append("</div>");
        }

        if (showDate)
        {
            html.Append("<div style=\"margin:8px 0 0 0;font-family:").Append(Font).Append(";font-size:").Append(Style.SmallFontSize)
                .Append("px;line-height:").Append(Style.SmallFontSize + 6).Append("px;mso-line-height-rule:exactly;color:")
                .Append(colour.Foreground).Append(";\">Report date: ").Append(HtmlHelper.Encode(context.FormattedGeneratedAt)).Append("</div>");
        }

        html.Append("</td></tr><tr><td height=\"4\" bgcolor=\"").Append(Palette.Crimson).Append("\" style=\"height:4px;background-color:")
            .Append(Palette.Crimson).Append(";font-size:0;line-height:0;mso-line-height-rule:exactly;\">&nbsp;</td></tr></table>");
    }
}
