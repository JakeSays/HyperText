// CodeGenerator produced this file from SVG.idl and ElementClasses.txt. Change them and run the
// tool again.

using System.Collections.Immutable;
using HyperText.Dom.Geometry;

namespace HyperText.Dom.Svg;

/// <summary>Several connected lines.</summary>
public sealed partial class SvgPolylineElement : SvgGeometryElement
{
    /// <summary>
    /// The points in the <c>points</c> attribute. If this is missing or not valid, the list is
    /// empty.
    /// </summary>
    public ImmutableArray<DomPoint> Points
    {
        get => GetPoints("points");
        set => SetText("points", SvgValues.Join(value));
    }

    internal SvgPolylineElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
