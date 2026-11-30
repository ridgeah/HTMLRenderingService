namespace Progressive.HtmlRendering.API.Models;

public sealed class HeaderComponent
{
    public string? Title { get; set; }

    public string? Subtitle { get; set; }

    public bool? ShowDate { get; set; }

    public string? Color { get; set; }
}

public sealed class HeadingComponent
{
    public string? Text { get; set; }

    public string? Color { get; set; }
}

public sealed class TextComponent
{
    public string? Text { get; set; }

    public string? Align { get; set; }

    public bool Bold { get; set; }
}

public sealed class CalloutComponent
{
    public string? Title { get; set; }

    public string? Text { get; set; }

    public string? Color { get; set; }
}

public sealed class ButtonComponent
{
    public string? Text { get; set; }

    public string? Url { get; set; }

    public string? Color { get; set; }

    public string? Align { get; set; }
}

public sealed class DividerComponent
{
    public string? Color { get; set; }
}

public sealed class SpacerComponent
{
    public int? Height { get; set; }
}

public sealed class FooterComponent
{
    public bool? ShowDate { get; set; }
}
