// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>A list with bullets.</summary>
public sealed partial class UnorderedListElement : HtmlElement
{
    /// <summary>Whether the element has the <c>compact</c> attribute.</summary>
    public bool IsCompact
    {
        get => HasAttribute(HtmlAttribute.Compact);
        set => SetFlag(HtmlAttribute.Compact, value);
    }

    /// <summary>The <c>type</c> attribute, or an empty string.</summary>
    public string Type
    {
        get => GetAttribute(HtmlAttribute.Type) ?? "";
        set => SetAttribute(HtmlAttribute.Type, value);
    }

    internal UnorderedListElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
