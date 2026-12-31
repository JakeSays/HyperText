// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>An item of a list.</summary>
public sealed partial class ListItemElement : HtmlElement
{
    /// <summary>
    /// The number in the <c>value</c> attribute. If this is missing or not valid, the value is 0.
    /// </summary>
    public int Value
    {
        get => GetInteger(HtmlAttribute.Value, 0);
        set => SetInteger(HtmlAttribute.Value, value);
    }

    /// <summary>The <c>type</c> attribute, or an empty string.</summary>
    public string Type
    {
        get => GetAttribute(HtmlAttribute.Type) ?? "";
        set => SetAttribute(HtmlAttribute.Type, value);
    }

    internal ListItemElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
