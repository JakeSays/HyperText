// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>Text whose spaces and line breaks matter.</summary>
public sealed partial class PreformattedElement : HtmlElement
{
    /// <summary>
    /// The number in the <c>width</c> attribute. If this is missing or not valid, the value is 0.
    /// </summary>
    public int Width
    {
        get => GetInteger(HtmlAttribute.Width, 0);
        set => SetInteger(HtmlAttribute.Width, value);
    }

    internal PreformattedElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
