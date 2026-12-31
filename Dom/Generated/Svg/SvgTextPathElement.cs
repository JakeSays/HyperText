// CodeGenerator produced this file from SVG.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Svg;

/// <summary>A text that follows a path.</summary>
public sealed partial class SvgTextPathElement : SvgTextContentElement
{
    /// <summary>
    /// The length in the <c>startOffset</c> attribute. If this is missing or not valid, the value
    /// is <c>0</c>.
    /// </summary>
    public SvgLength StartOffset
    {
        get => GetLength("startOffset", 0);
        set => SetText("startOffset", value.ToString());
    }

    /// <summary>
    /// The keyword in the <c>method</c> attribute. If this is missing or not valid, the value is
    /// <c>align</c>.
    /// </summary>
    public SvgTextPathMethod Method
    {
        get => GetKeyword("method", SvgKeywords.TextPathMethod, SvgTextPathMethod.Align);
        set => SetKeyword("method", SvgKeywords.TextPathMethod, value);
    }

    /// <summary>
    /// The keyword in the <c>spacing</c> attribute. If this is missing or not valid, the value is
    /// <c>exact</c>.
    /// </summary>
    public SvgTextPathSpacing Spacing
    {
        get => GetKeyword("spacing", SvgKeywords.TextPathSpacing, SvgTextPathSpacing.Exact);
        set => SetKeyword("spacing", SvgKeywords.TextPathSpacing, value);
    }

    /// <summary>
    /// The keyword in the <c>side</c> attribute. If this is missing or not valid, the value is
    /// <c>left</c>.
    /// </summary>
    public SvgTextPathSide Side
    {
        get => GetKeyword("side", SvgKeywords.TextPathSide, SvgTextPathSide.Left);
        set => SetKeyword("side", SvgKeywords.TextPathSide, value);
    }

    /// <summary>
    /// The text of the <c>href</c> or <c>xlink:href</c> attribute, or an empty string.
    /// </summary>
    public string Href
    {
        get => LinkText ?? "";
        set => ChangeLinkText(value);
    }

    internal SvgTextPathElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
