using System.Collections.Immutable;
using System.Text;
using Std.Html.Css.Values;
using Std.Html.Dom.Svg;

namespace Std.Html.Css.Shapes;

// A shape of lines and curves in the form of SVG, such as "path("M 0 0 L 10 10")".
internal sealed class CssPathValue : CssValue
{
    public ImmutableArray<SvgPathSegment> Segments { get; }

    // Whether an area inside of two parts of the path is outside of the shape.
    public bool IsEvenOdd { get; }

    public CssPathValue(ImmutableArray<SvgPathSegment> segments, bool isEvenOdd = false)
    {
        Segments = segments;
        IsEvenOdd = isEvenOdd;
    }

    // The coordinates of the computed value relate to the origin.
    public override CssValue Compute(CssValueContext context)
    {
        foreach (var segment in Segments)
        {
            if (segment.IsRelative)
            {
                return new CssPathValue(SvgPathConverter.ConvertToAbsolute(Segments), IsEvenOdd);
            }
        }

        return this;
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append("path(");
        if (IsEvenOdd)
        {
            output.Append("evenodd, ");
        }

        output.Append('"').AppendJoin(' ', Segments).Append("\")");
    }
}
