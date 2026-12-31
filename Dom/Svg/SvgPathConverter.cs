using System.Collections.Immutable;
using HyperText.Dom.Geometry;

namespace HyperText.Dom.Svg;

internal static class SvgPathConverter
{
    // The same path, but the coordinates of all commands relate to the origin. The kinds of the
    // commands stay as they are.
    public static ImmutableArray<SvgPathSegment> ConvertToAbsolute(ImmutableArray<SvgPathSegment> segments)
    {
        var output = ImmutableArray.CreateBuilder<SvgPathSegment>(segments.Length);
        var current = default(DomPoint);
        var start = default(DomPoint);
        foreach (var segment in segments)
        {
            var absolute = ConvertToAbsolute(segment, current);
            output.Add(absolute);
            var values = absolute.Values;
            switch (absolute.Kind)
            {
                case 'M':
                    current = new DomPoint(values[0], values[1]);
                    start = current;
                    break;
                case 'H':
                    current = new DomPoint(values[0], current.Y);
                    break;
                case 'V':
                    current = new DomPoint(current.X, values[0]);
                    break;
                case 'Z':
                    current = start;
                    break;
                default:
                    current = new DomPoint(values[^2], values[^1]);
                    break;
            }
        }

        return output.MoveToImmutable();
    }

    private static SvgPathSegment ConvertToAbsolute(SvgPathSegment segment, DomPoint current)
    {
        if (!segment.IsRelative)
        {
            return segment;
        }

        // The first numbers of an arc are not coordinates.
        const int ArcEndIndex = 5;
        var values = segment.Values.ToBuilder();
        var start = segment.Kind is 'A'
            ? ArcEndIndex
            : 0;
        for (var i = start; i < values.Count; i++)
        {
            var isVertical = segment.Kind switch
            {
                'H' => false,
                'V' => true,
                'A' => i > ArcEndIndex,
                _ => i % 2 == 1,
            };
            values[i] += isVertical
                ? current.Y
                : current.X;
        }

        return new SvgPathSegment(segment.Kind, values.DrainToImmutable());
    }
}
