// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>The label of a form field.</summary>
public sealed partial class LabelElement : HtmlElement
{
    /// <summary>The <c>for</c> attribute, or an empty string.</summary>
    public string For
    {
        get => GetAttribute(HtmlAttribute.For) ?? "";
        set => SetAttribute(HtmlAttribute.For, value);
    }

    internal LabelElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
