namespace HyperText.Dom.Elements;

public sealed partial class InlineFrameElement
{
    /// <summary>
    /// The markup of the inner document from the <c>srcdoc</c> attribute, or an empty string.
    /// </summary>
    public string SourceDocument
    {
        get => GetAttribute(HtmlAttribute.Srcdoc) ?? "";
        set => SetAttribute(HtmlAttribute.Srcdoc, value);
    }
}
