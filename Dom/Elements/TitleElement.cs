namespace HyperText.Dom.Elements;

public sealed partial class TitleElement
{
    /// <summary>The text of the title.</summary>
    public string Text
    {
        get => GetChildText();
        set => TextContent = value;
    }
}
