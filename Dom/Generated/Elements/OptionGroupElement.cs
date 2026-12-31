// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>A group of options.</summary>
public sealed partial class OptionGroupElement : HtmlElement
{
    /// <summary>Whether the element has the <c>disabled</c> attribute.</summary>
    public bool IsDisabled
    {
        get => HasAttribute(HtmlAttribute.Disabled);
        set => SetFlag(HtmlAttribute.Disabled, value);
    }

    /// <summary>The <c>label</c> attribute, or an empty string.</summary>
    public string Label
    {
        get => GetAttribute(HtmlAttribute.Label) ?? "";
        set => SetAttribute(HtmlAttribute.Label, value);
    }

    internal OptionGroupElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
