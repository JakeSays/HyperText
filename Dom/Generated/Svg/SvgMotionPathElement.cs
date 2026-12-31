// CodeGenerator produced this file from svg-animations.idl and ElementClasses.txt. Change them and
// run the tool again.

namespace HyperText.Dom.Svg;

/// <summary>The path for the movement of an element.</summary>
public sealed partial class SvgMotionPathElement : SvgElement
{
    /// <summary>
    /// The text of the <c>href</c> or <c>xlink:href</c> attribute, or an empty string.
    /// </summary>
    public string Href
    {
        get => LinkText ?? "";
        set => ChangeLinkText(value);
    }

    internal SvgMotionPathElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
