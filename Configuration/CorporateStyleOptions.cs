using System.Text.RegularExpressions;

namespace Progressive.HtmlRendering.API.Configuration;

/// <summary>
/// Centralised corporate styling configuration used by every component renderer.
/// </summary>
public sealed partial class CorporateStyleOptions
{
    public const string SectionName = "CorporateStyle";

    public string CompanyName { get; set; } = "Progressive Technology";

    public string FooterDisclaimer { get; set; } =
        "This is an automated notification. Please do not reply directly to this email.";

    public string FontFamily { get; set; } = "Arial, Helvetica, sans-serif";

    public int ContentWidth { get; set; } = 680;

    public int ContentPadding { get; set; } = 24;

    public int ComponentSpacing { get; set; } = 16;

    public int CellPadding { get; set; } = 8;

    public int BaseFontSize { get; set; } = 14;

    public int SmallFontSize { get; set; } = 12;

    public int GridFontSize { get; set; } = 13;

    public int TitleFontSize { get; set; } = 24;

    public int SubtitleFontSize { get; set; } = 15;

    public int HeadingFontSize { get; set; } = 16;

    public int KpiValueFontSize { get; set; } = 26;

    public int BorderRadius { get; set; } = 4;

    public CorporatePalette Colours { get; set; } = new();

    public bool IsValid() =>
        SafeFontFamilyPattern().IsMatch(FontFamily)
        && ContentWidth is >= 320 and <= 1200
        && new[] { ContentPadding, ComponentSpacing, CellPadding, BorderRadius }.All(v => v is >= 0 and <= 64)
        && new[] { BaseFontSize, SmallFontSize, GridFontSize, TitleFontSize, SubtitleFontSize, HeadingFontSize, KpiValueFontSize }.All(v => v is >= 8 and <= 72)
        && Colours.IsValid();

    [GeneratedRegex("^[A-Za-z0-9 ,'\\-]{1,200}$")]
    private static partial Regex SafeFontFamilyPattern();
}

/// <summary>
/// Progressive Technology corporate colour palette.
/// </summary>
public sealed partial class CorporatePalette
{
    public string Primary { get; set; } = "#37424A";

    public string Black { get; set; } = "#000000";

    public string Crimson { get; set; } = "#CB0044";

    public string Blue { get; set; } = "#00A9E0";

    public string Amber { get; set; } = "#F0AB00";

    public string SuccessGreen { get; set; } = "#278653";

    public string LightBackground { get; set; } = "#F4F6F7";

    public string Border { get; set; } = "#E1E5E8";

    public string White { get; set; } = "#FFFFFF";

    public bool IsValid() =>
        new[] { Primary, Black, Crimson, Blue, Amber, SuccessGreen, LightBackground, Border, White }
            .All(c => c is not null && HexColourPattern().IsMatch(c));

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
    private static partial Regex HexColourPattern();
}
