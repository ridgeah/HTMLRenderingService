using System.Net;
using System.Text.RegularExpressions;

namespace Progressive.HtmlRendering.API.Helpers;

/// <summary>
/// HTML encoding and attribute validation helpers. All user-supplied text must pass through these methods.
/// </summary>
public static partial class HtmlHelper
{
    public static readonly IReadOnlyList<string> SupportedAlignments = ["left", "center", "centre", "right"];

    public static string Encode(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);

    public static string EncodeMultiline(string? value) =>
        Encode(value).Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\n", "<br />", StringComparison.Ordinal);

    public static bool TryNormalizeAlignment(string? value, out string alignment)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case null or "" or "left":
                alignment = "left";
                return true;
            case "center" or "centre":
                alignment = "center";
                return true;
            case "right":
                alignment = "right";
                return true;
            default:
                alignment = "left";
                return false;
        }
    }

    public static string NormalizeAlignment(string? value) =>
        TryNormalizeAlignment(value, out var alignment) ? alignment : "left";

    /// <summary>Validates widths such as "25%", "120" or "120px" and returns the HTML width attribute value.</summary>
    public static bool TryNormalizeWidth(string? value, out string? width)
    {
        width = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        var match = WidthPattern().Match(value.Trim());
        if (!match.Success)
        {
            return false;
        }

        var number = int.Parse(match.Groups["value"].Value, System.Globalization.CultureInfo.InvariantCulture);
        var isPercent = match.Groups["unit"].Value == "%";
        if (number <= 0 || (isPercent && number > 100))
        {
            return false;
        }

        width = isPercent ? $"{number}%" : number.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return true;
    }

    public static bool IsPermittedUrl(string? url, IReadOnlyCollection<string> allowedSchemes, int maxLength, out Uri? uri)
    {
        uri = null;
        if (string.IsNullOrWhiteSpace(url) || url.Length > maxLength)
        {
            return false;
        }

        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var parsed))
        {
            return false;
        }

        if (!allowedSchemes.Contains(parsed.Scheme, StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }

        if ((parsed.Scheme == Uri.UriSchemeHttp || parsed.Scheme == Uri.UriSchemeHttps) && string.IsNullOrEmpty(parsed.Host))
        {
            return false;
        }

        uri = parsed;
        return true;
    }

    [GeneratedRegex("^(?<value>\\d{1,4})(?<unit>%|px)?$", RegexOptions.IgnoreCase)]
    private static partial Regex WidthPattern();
}
