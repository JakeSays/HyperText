// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>A paragraph.</summary>
public sealed partial class ParagraphElement : HtmlElement
{
    /// <summary>The <c>align</c> attribute, or an empty string.</summary>
    public string Align
    {
        get => GetAttribute(HtmlAttribute.Align) ?? "";
        set => SetAttribute(HtmlAttribute.Align, value);
    }

    internal ParagraphElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
