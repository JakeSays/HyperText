// CodeGenerator produced this file from css-masking.idl and ElementClasses.txt. Change them and run
// the tool again.

using System.Collections.Immutable;

namespace HyperText.Dom.Svg;

/// <summary>A shape that cuts off the parts of other elements outside of it.</summary>
public sealed partial class SvgClipPathElement : SvgElement
{
    /// <summary>
    /// The keyword in the <c>clipPathUnits</c> attribute. If this is missing or not valid, the
    /// value is <c>userSpaceOnUse</c>.
    /// </summary>
    public SvgUnits ClipPathUnits
    {
        get => GetKeyword("clipPathUnits", SvgKeywords.Units, SvgUnits.UserSpaceOnUse);
        set => SetKeyword("clipPathUnits", SvgKeywords.Units, value);
    }

    /// <summary>
    /// The transformations in the <c>transform</c> attribute. If this is missing or not valid, the
    /// list is empty.
    /// </summary>
    public ImmutableArray<SvgTransform> Transforms
    {
        get => GetTransforms("transform");
        set => SetText("transform", SvgValues.Join(value));
    }

    internal SvgClipPathElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
