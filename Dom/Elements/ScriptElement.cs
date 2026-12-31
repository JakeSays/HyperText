namespace HyperText.Dom.Elements;

public sealed partial class ScriptElement
{
    /// <summary>
    /// The absolute URI from the <c>src</c> attribute, or its text if that is not a URI.
    /// </summary>
    public string Source
    {
        get => GetUri(HtmlAttribute.Src);
        set => SetAttribute(HtmlAttribute.Src, value);
    }

    /// <summary>
    /// Whether the document does not wait for the script. This is also true for an element that
    /// code created, until the <c>async</c> attribute changes.
    /// </summary>
    public bool IsAsynchronous
    {
        get => ForcesAsynchronous || HasAttribute(HtmlAttribute.Async);
        set
        {
            ForcesAsynchronous = false;
            SetFlag(HtmlAttribute.Async, value);
        }
    }

    /// <summary>The script itself.</summary>
    public string Text
    {
        get => GetChildText();
        set => TextContent = value;
    }

    // The parser sets this to false for the elements that it creates.
    internal bool ForcesAsynchronous { get; set; } = true;

    private protected override void UpdateAfterAttributeChange(AttributeName name, string? oldValue)
    {
        base.UpdateAfterAttributeChange(name, oldValue);
        if (name.Attribute is HtmlAttribute.Async && oldValue is null)
        {
            ForcesAsynchronous = false;
        }
    }
}
