using System.Text;
using Microsoft.Extensions.Options;
using Progressive.HtmlRendering.API.Configuration;
using Progressive.HtmlRendering.API.Helpers;

namespace Progressive.HtmlRendering.API.Layouts;

/// <summary>
/// Email-safe document shell: XHTML doctype, table-based centred container and Outlook conditional comments.
/// </summary>
public sealed class EmailLayout(IOptions<CorporateStyleOptions> options)
{
    private readonly CorporateStyleOptions _style = options.Value;

    public string Build(string? title, IEnumerable<string> bodyComponents, IEnumerable<string> footerComponents)
    {
        var c = _style.Colours;
        var font = HtmlHelper.Encode(_style.FontFamily);
        var width = _style.ContentWidth;
        var html = new StringBuilder(8192);

        html.Append("<!DOCTYPE html PUBLIC \"-//W3C//DTD XHTML 1.0 Transitional//EN\" \"http://www.w3.org/TR/xhtml1/DTD/xhtml1-transitional.dtd\">")
            .Append("<html xmlns=\"http://www.w3.org/1999/xhtml\" xmlns:v=\"urn:schemas-microsoft-com:vml\" xmlns:o=\"urn:schemas-microsoft-com:office:office\" lang=\"en\">")
            .Append("<head>")
            .Append("<meta http-equiv=\"Content-Type\" content=\"text/html; charset=utf-8\" />")
            .Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0\" />")
            .Append("<meta http-equiv=\"X-UA-Compatible\" content=\"IE=edge\" />")
            .Append("<meta name=\"x-apple-disable-message-reformatting\" />")
            .Append("<title>").Append(HtmlHelper.Encode(title)).Append("</title>")
            .Append("<!--[if mso]><xml><o:OfficeDocumentSettings><o:AllowPNG/><o:PixelsPerInch>96</o:PixelsPerInch></o:OfficeDocumentSettings></xml>")
            .Append("<style type=\"text/css\">table,td,th,div,p,a,span{font-family:Arial,Helvetica,sans-serif !important;}table{border-collapse:collapse;}</style><![endif]-->")
            .Append("</head>")
            .Append("<body style=\"margin:0;padding:0;width:100%;background-color:").Append(c.LightBackground)
            .Append(";-webkit-text-size-adjust:100%;-ms-text-size-adjust:100%;font-family:").Append(font).Append(";\">")
            .Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" bgcolor=\"").Append(c.LightBackground)
            .Append("\" style=\"border-collapse:collapse;width:100%;background-color:").Append(c.LightBackground).Append(";\">")
            .Append("<tr><td align=\"center\" style=\"padding:24px 12px;\">")
            .Append("<!--[if mso]><table role=\"presentation\" width=\"").Append(width).Append("\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" align=\"center\"><tr><td><![endif]-->")
            .Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" bgcolor=\"").Append(c.White)
            .Append("\" style=\"border-collapse:collapse;width:100%;max-width:").Append(width).Append("px;background-color:").Append(c.White)
            .Append(";border:1px solid ").Append(c.Border).Append(";\">");

        foreach (var component in bodyComponents)
        {
            html.Append("<tr><td style=\"padding:0;\">").Append(component).Append("</td></tr>");
        }

        html.Append("<tr><td height=\"").Append(_style.ContentPadding).Append("\" style=\"height:").Append(_style.ContentPadding)
            .Append("px;font-size:0;line-height:0;mso-line-height-rule:exactly;\">&nbsp;</td></tr>")
            .Append("</table>");

        var footers = footerComponents.ToList();
        if (footers.Count > 0)
        {
            html.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"border-collapse:collapse;width:100%;max-width:")
                .Append(width).Append("px;\">");
            foreach (var footer in footers)
            {
                html.Append("<tr><td style=\"padding:0;\">").Append(footer).Append("</td></tr>");
            }

            html.Append("</table>");
        }

        html.Append("<!--[if mso]></td></tr></table><![endif]-->")
            .Append("</td></tr></table>")
            .Append("</body></html>");

        return html.ToString();
    }
}
