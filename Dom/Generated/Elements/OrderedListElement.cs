// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>A list with numbers.</summary>
public sealed partial class OrderedListElement : HtmlElement
{
    /// <summary>Whether the element has the <c>reversed</c> attribute.</summary>
    public bool IsReversed
    {
        get => HasAttribute(HtmlAttribute.Reversed);
        set => SetFlag(HtmlAttribute.Reversed, value);
    }

    /// <summary>
    /// The number in the <c>start</c> attribute. If this is missing or not valid, the value is 1.
    /// </summary>
    public int Start
    {
        get => GetInteger(HtmlAttribute.Start, 1);
        set => SetInteger(HtmlAttribute.Start, value);
    }

    /// <summary>The <c>type</c> attribute, or an empty string.</summary>
    public string Type
    {
        get => GetAttribute(HtmlAttribute.Type) ?? "";
        set => SetAttribute(HtmlAttribute.Type, value);
    }

    /// <summary>Whether the element has the <c>compact</c> attribute.</summary>
    public bool IsCompact
    {
        get => HasAttribute(HtmlAttribute.Compact);
        set => SetFlag(HtmlAttribute.Compact, value);
    }

    internal OrderedListElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
