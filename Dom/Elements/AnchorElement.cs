namespace HyperText.Dom.Elements;

public sealed partial class AnchorElement
{
    /// <summary>
    /// The text of the link, which is the same as <see cref="ContainerNode.TextContent" />.
    /// </summary>
    public string Text
    {
        get => TextContent ?? "";
        set => TextContent = value;
    }
}
