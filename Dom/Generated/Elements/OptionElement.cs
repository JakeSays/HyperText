// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>An option of a list.</summary>
public sealed partial class OptionElement : HtmlElement
{
    /// <summary>Whether the element has the <c>disabled</c> attribute.</summary>
    public bool IsDisabled
    {
        get => HasAttribute(HtmlAttribute.Disabled);
        set => SetFlag(HtmlAttribute.Disabled, value);
    }

    /// <summary>Whether the element has the <c>selected</c> attribute.</summary>
    public bool IsSelectedByDefault
    {
        get => HasAttribute(HtmlAttribute.Selected);
        set => SetFlag(HtmlAttribute.Selected, value);
    }

    internal OptionElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
