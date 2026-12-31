using System.Collections.Immutable;
using System.Text;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Dom.Svg;

namespace HyperText.Css.Shapes;

// A shape of lines and curves in the form of SVG, such as "path("M 0 0 L 10 10")".
internal sealed class CssPathValue : CssValue
{
    public ImmutableArray<SvgPathSegment> Segments { get; }

    // Whether an area inside of two parts of the path is outside of the shape.
    public bool IsEvenOdd { get; }

    // The commands of the style sheet, whose coordinates can relate to the point before them
    private readonly ImmutableArray<SvgPathSegment> _originalSegments;

    public CssPathValue(ImmutableArray<SvgPathSegment> segments, bool isEvenOdd = false)
        : this(segments, segments, isEvenOdd)
    {
    }

    private CssPathValue(ImmutableArray<SvgPathSegment> segments, ImmutableArray<SvgPathSegment> originalSegments, bool isEvenOdd)
    {
        Segments = segments;
        IsEvenOdd = isEvenOdd;
        _originalSegments = originalSegments;
    }

    // The coordinates of the computed value relate to the origin.
    public override CssValue Compute(CssValueContext context)
    {
        foreach (var segment in Segments)
        {
            if (segment.IsRelative)
            {
                return new CssPathValue(SvgPathConverter.ConvertToAbsolute(Segments), Segments, IsEvenOdd);
            }
        }

        return this;
    }

    // Creates the same shape in the form "shape()", which has the same commands. Its lengths
    // contain the zoom, in contrast to the numbers of a path. The result is null if the path is
    // empty.
    public CssShapeValue? ConvertToShape(double zoom)
    {
        if (_originalSegments.IsEmpty)
        {
            return null;
        }

        var commands = ImmutableArray.CreateBuilder<CssShapeCommand>(_originalSegments.Length - 1);
        foreach (var segment in _originalSegments.AsSpan(1..))
        {
            commands.Add(CreateCommand(segment, zoom));
        }

        return new CssShapeValue(CreatePoint(_originalSegments[0].Values, 0, zoom), commands.MoveToImmutable(), IsEvenOdd);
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

    private static CssShapeCommand CreateCommand(SvgPathSegment segment, double zoom)
    {
        const int PointLength = 2;
        var values = segment.Values;
        switch (segment.Kind)
        {
            case 'Z':
                return CssShapeCommand.Close;
            case 'H':
            case 'V':
                return new CssShapeCommand(segment.Command, CreateLength(values[0], zoom));
            case 'A':
                var angle = CssNumericValue.Create(values[2], CssUnit.Degree);
                var arc = new CssShapeArc(CreateLength(values[0], zoom), CreateLength(values[1], zoom), angle, values[3] != 0, values[4] != 0);
                return new CssShapeCommand(segment.Command, CreatePoint(values, 5, zoom), null, arc);
            default:
                var origin = segment.IsRelative
                    ? CssValueKeyword.Start
                    : CssValueKeyword.Origin;
                var controlPoints = ImmutableArray.CreateBuilder<CssShapePoint>();
                for (var i = 0; i < values.Length - PointLength; i += PointLength)
                {
                    controlPoints.Add(new CssShapePoint(CreatePoint(values, i, zoom), origin));
                }

                return new CssShapeCommand(segment.Command, CreatePoint(values, values.Length - PointLength, zoom), controlPoints.DrainToImmutable());
        }
    }

    private static CssPairValue CreatePoint(ImmutableArray<double> values, int index, double zoom)
    {
        return new CssPairValue(CreateLength(values[index], zoom), CreateLength(values[index + 1], zoom), true);
    }

    private static CssNumericValue CreateLength(double number, double zoom)
    {
        return CssNumericValue.Create(number * zoom, CssUnit.Pixel);
    }
}
