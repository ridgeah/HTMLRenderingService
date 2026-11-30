using System.Text;
using Microsoft.Extensions.Options;
using Progressive.HtmlRendering.API.Configuration;
using Progressive.HtmlRendering.API.Helpers;
using Progressive.HtmlRendering.API.Models;

namespace Progressive.HtmlRendering.API.Renderers;

public sealed class TextRenderer(IOptions<CorporateStyleOptions> style, ColourHelper colours)
    : ComponentRendererBase<TextComponent>(style, colours)
{
    public override string ComponentType => "text";

    public override string Description => "Paragraph text with left, center or right alignment and optional bold styling.";

    protected override void ValidateModel(TextComponent model, ComponentValidationContext context)
    {
        ValidateRequiredText(context, "text", model.Text);
        ValidateAlignment(context, "align", model.Align);
    }

    protected override void Render(TextComponent model, RenderContext context, StringBuilder html)
    {
        var align = HtmlHelper.NormalizeAlignment(model.Align);

        AppendBlockStart(html, align);
        html.Append("<p style=\"margin:0;font-family:").Append(Font).Append(";font-size:").Append(Style.BaseFontSize)
            .Append("px;line-height:").Append(Style.BaseFontSize + 7).Append("px;mso-line-height-rule:exactly;color:").Append(Palette.Primary)
            .Append(";text-align:").Append(align).Append(";font-weight:").Append(model.Bold ? "bold" : "normal")
            .Append(";word-wrap:break-word;\">")
            .Append(HtmlHelper.EncodeMultiline(model.Text))
            .Append("</p>");
        AppendBlockEnd(html);
    }
}
