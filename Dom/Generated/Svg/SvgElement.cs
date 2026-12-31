// CodeGenerator produced this file from SVG.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Svg;

/// <summary>
/// An element of SVG. Most elements belong to a class of their own with further properties.
/// </summary>
public partial class SvgElement : Element
{
    /// <summary>Whether the element has the <c>autofocus</c> attribute.</summary>
    public bool HasAutofocus
    {
        get => HasAttribute(HtmlAttribute.Autofocus);
        set => SetFlag(HtmlAttribute.Autofocus, value);
    }

    internal SvgElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
