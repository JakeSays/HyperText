// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>An old form of an unordered list.</summary>
public sealed partial class DirectoryElement : HtmlElement
{
    /// <summary>Whether the element has the <c>compact</c> attribute.</summary>
    public bool IsCompact
    {
        get => HasAttribute(HtmlAttribute.Compact);
        set => SetFlag(HtmlAttribute.Compact, value);
    }

    internal DirectoryElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
