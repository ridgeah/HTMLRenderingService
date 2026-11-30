namespace Progressive.HtmlRendering.API.Models;

/// <summary>
/// Root request describing the document to render.
/// </summary>
public sealed class HtmlRenderRequest
{
    public string? Title { get; set; }

    public string? Subtitle { get; set; }

    public bool ShowDate { get; set; }

    public bool ShowFooter { get; set; } = true;

    public List<HtmlComponent?>? Components { get; set; }
}
