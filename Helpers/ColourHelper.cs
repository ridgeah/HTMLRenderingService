using Microsoft.Extensions.Options;
using Progressive.HtmlRendering.API.Configuration;
using Progressive.HtmlRendering.API.Models;

namespace Progressive.HtmlRendering.API.Helpers;

/// <summary>
/// Resolves predefined corporate colour tokens to background/foreground colour pairs.
/// Arbitrary colours or CSS are never accepted from the caller.
/// </summary>
public sealed class ColourHelper
{
    public const string Primary = "primary";
    public const string Black = "black";
    public const string Danger = "danger";
    public const string Info = "info";
    public const string Warning = "warning";
    public const string Success = "success";
    public const string Neutral = "neutral";

    public static readonly IReadOnlyList<string> Tokens = [Primary, Black, Danger, Info, Warning, Success, Neutral];

    private readonly Dictionary<string, ColourTokenDescriptor> _palette;

    public ColourHelper(IOptions<CorporateStyleOptions> options)
    {
        var c = options.Value.Colours;
        _palette = new Dictionary<string, ColourTokenDescriptor>(StringComparer.OrdinalIgnoreCase)
        {
            [Primary] = new(Primary, c.Primary, c.White),
            [Black] = new(Black, c.Black, c.White),
            [Danger] = new(Danger, c.Crimson, c.White),
            [Info] = new(Info, c.Blue, c.White),
            [Warning] = new(Warning, c.Amber, c.Black),
            [Success] = new(Success, c.SuccessGreen, c.White),
            [Neutral] = new(Neutral, c.LightBackground, c.Primary)
        };
    }

    public bool IsValidToken(string? token) => token is not null && _palette.ContainsKey(token.Trim());

    public ColourTokenDescriptor Resolve(string? token, string defaultToken) =>
        token is not null && _palette.TryGetValue(token.Trim(), out var colour) ? colour : _palette[defaultToken];

    public IReadOnlyList<ColourTokenDescriptor> GetPalette() => Tokens.Select(t => _palette[t]).ToList();
}
