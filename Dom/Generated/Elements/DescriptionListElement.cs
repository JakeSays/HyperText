// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>A list of terms with descriptions.</summary>
public sealed partial class DescriptionListElement : HtmlElement
{
    /// <summary>Whether the element has the <c>compact</c> attribute.</summary>
    public bool IsCompact
    {
        get => HasAttribute(HtmlAttribute.Compact);
        set => SetFlag(HtmlAttribute.Compact, value);
    }

    internal DescriptionListElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
