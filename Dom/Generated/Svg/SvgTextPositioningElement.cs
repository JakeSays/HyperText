// CodeGenerator produced this file from SVG.idl and ElementClasses.txt. Change them and run the
// tool again.

using System.Collections.Immutable;

namespace HyperText.Dom.Svg;

/// <summary>The base of the elements of SVG that choose a place for each letter.</summary>
public abstract partial class SvgTextPositioningElement : SvgTextContentElement
{
    /// <summary>
    /// The lengths in the <c>x</c> attribute. If this is missing or not valid, the list is empty.
    /// </summary>
    public ImmutableArray<SvgLength> X
    {
        get => GetLengths("x");
        set => SetText("x", SvgValues.Join(value));
    }

    /// <summary>
    /// The lengths in the <c>y</c> attribute. If this is missing or not valid, the list is empty.
    /// </summary>
    public ImmutableArray<SvgLength> Y
    {
        get => GetLengths("y");
        set => SetText("y", SvgValues.Join(value));
    }

    /// <summary>
    /// The lengths in the <c>dx</c> attribute. If this is missing or not valid, the list is empty.
    /// </summary>
    public ImmutableArray<SvgLength> OffsetX
    {
        get => GetLengths("dx");
        set => SetText("dx", SvgValues.Join(value));
    }

    /// <summary>
    /// The lengths in the <c>dy</c> attribute. If this is missing or not valid, the list is empty.
    /// </summary>
    public ImmutableArray<SvgLength> OffsetY
    {
        get => GetLengths("dy");
        set => SetText("dy", SvgValues.Join(value));
    }

    /// <summary>
    /// The numbers in the <c>rotate</c> attribute. If this is missing or not valid, the list is
    /// empty.
    /// </summary>
    public ImmutableArray<double> Rotations
    {
        get => GetNumbers("rotate");
        set => SetText("rotate", SvgValues.Join(value));
    }

    private protected SvgTextPositioningElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
