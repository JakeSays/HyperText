using System.Collections.Immutable;
using HyperText.Css.Shapes;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Dom.Svg;

namespace HyperText.Style.Animations;

// The shapes of properties such as "clip-path". Both have to consist of the same parts.
internal sealed partial class ValueMixer
{
    private static readonly CssPairValue Middle = new(
        CssNumericValue.Create(FullPercentage / 2, CssUnit.Percentage),
        CssNumericValue.Create(FullPercentage / 2, CssUnit.Percentage));

    private CssValue? MixShapes(CssValue first, CssValue second)
    {
        return (first, second) switch
        {
            (CssInsetValue firstInset, CssInsetValue secondInset) => MixInsets(firstInset, secondInset),
            (CssEllipseValue firstEllipse, CssEllipseValue secondEllipse) => MixEllipses(firstEllipse, secondEllipse),
            (CssPolygonValue firstPolygon, CssPolygonValue secondPolygon) => MixPolygons(firstPolygon, secondPolygon),
            (CssPathValue firstPath, CssPathValue secondPath) => MixPaths(firstPath, secondPath),
            (CssShapeValue firstShape, CssShapeValue secondShape) => MixCommands(firstShape, secondShape),
            _ => null,
        };
    }

    private CssInsetValue? MixInsets(CssInsetValue first, CssInsetValue second)
    {
        if (MixSides(first.Distances, second.Distances) is not { } distances)
        {
            return null;
        }

        if (first.Corners is null && second.Corners is null)
        {
            return new CssInsetValue(distances, null);
        }

        var sharpCorners = CssShapeCorners.Create([CssNumericValue.Create(0, CssUnit.Pixel)], [CssNumericValue.Create(0, CssUnit.Pixel)]);
        var firstCorners = first.Corners ?? sharpCorners;
        var secondCorners = second.Corners ?? sharpCorners;
        var limitedMixer = WithoutNegativeNumbers();
        return limitedMixer.MixSides(firstCorners.Horizontal, secondCorners.Horizontal) is { } horizontal
            && limitedMixer.MixSides(firstCorners.Vertical, secondCorners.Vertical) is { } vertical
                ? new CssInsetValue(distances, new CssShapeCorners(horizontal, vertical))
                : null;
    }

    private CssEllipseValue? MixEllipses(CssEllipseValue first, CssEllipseValue second)
    {
        if (first.IsCircle != second.IsCircle)
        {
            return null;
        }

        var limitedMixer = WithoutNegativeNumbers();
        var center = first.Center is null && second.Center is null
            ? null
            : MixPairs(first.Center ?? Middle, second.Center ?? Middle);

        // There is nothing between words such as "closest-side", even if both are equal.
        var radiusX = limitedMixer.MixNumbers(first.RadiusX, second.RadiusX);
        if (radiusX is null || (center is null && (first.Center ?? second.Center) is not null))
        {
            return null;
        }

        if (first.RadiusY is null || second.RadiusY is null)
        {
            return new CssEllipseValue(radiusX, null, center);
        }

        return limitedMixer.MixNumbers(first.RadiusY, second.RadiusY) is { } radiusY
            ? new CssEllipseValue(radiusX, radiusY, center)
            : null;
    }

    private CssPolygonValue? MixPolygons(CssPolygonValue first, CssPolygonValue second)
    {
        if (first.IsEvenOdd != second.IsEvenOdd || MixAll(first.Points, second.Points) is not { } points)
        {
            return null;
        }

        var zero = CssNumericValue.Create(0, CssUnit.Pixel);
        var radius = first.CornerRadius is null && second.CornerRadius is null
            ? null
            : MixNumbers(first.CornerRadius ?? zero, second.CornerRadius ?? zero);
        return new CssPolygonValue(points, radius, first.IsEvenOdd);
    }

    private CssPathValue? MixPaths(CssPathValue first, CssPathValue second)
    {
        if (first.IsEvenOdd != second.IsEvenOdd || first.Segments.Length != second.Segments.Length)
        {
            return null;
        }

        var segments = ImmutableArray.CreateBuilder<SvgPathSegment>(first.Segments.Length);
        for (var i = 0; i < first.Segments.Length; i++)
        {
            if (first.Segments[i].Mix(second.Segments[i], _firstWeight, _secondWeight) is not { } segment)
            {
                return null;
            }

            segments.Add(segment);
        }

        return new CssPathValue(segments.MoveToImmutable(), first.IsEvenOdd);
    }

    private CssShapeValue? MixCommands(CssShapeValue first, CssShapeValue second)
    {
        if (first.IsEvenOdd != second.IsEvenOdd || first.Commands.Length != second.Commands.Length || MixPairs(first.Start, second.Start) is not { } start)
        {
            return null;
        }

        var commands = ImmutableArray.CreateBuilder<CssShapeCommand>(first.Commands.Length);
        for (var i = 0; i < first.Commands.Length; i++)
        {
            if (MixCommands(first.Commands[i], second.Commands[i]) is not { } command)
            {
                return null;
            }

            commands.Add(command);
        }

        return new CssShapeValue(start, commands.MoveToImmutable(), first.IsEvenOdd);
    }

    private CssShapeCommand? MixCommands(CssShapeCommand first, CssShapeCommand second)
    {
        var hasSameForm = first.Letter == second.Letter
            && first.ControlPoints.Length == second.ControlPoints.Length
            && (first.Arc is null) == (second.Arc is null);
        if (!hasSameForm)
        {
            return null;
        }

        if (first.End is null || second.End is null)
        {
            return first;
        }

        var points = ImmutableArray.CreateBuilder<CssShapePoint>(first.ControlPoints.Length);
        for (var i = 0; i < first.ControlPoints.Length; i++)
        {
            var firstPoint = first.ControlPoints[i];
            var secondPoint = second.ControlPoints[i];
            if (firstPoint.Base != secondPoint.Base || MixPairs(firstPoint.Point, secondPoint.Point) is not { } point)
            {
                return null;
            }

            points.Add(new CssShapePoint(point, firstPoint.Base));
        }

        CssShapeArc? arc = null;
        if (first.Arc is not null && second.Arc is not null)
        {
            arc = MixArcs(first.Arc, second.Arc);
            if (arc is null)
            {
                return null;
            }
        }

        return Mix(first.End, second.End) is { } end
            ? new CssShapeCommand(first.Letter, end, points.MoveToImmutable(), arc)
            : null;
    }

    // Between two different arcs, the larger part and the clockwise direction win.
    private CssShapeArc? MixArcs(CssShapeArc first, CssShapeArc second)
    {
        var radiusX = MixNumbers(first.RadiusX, second.RadiusX);
        var radiusY = MixNumbers(first.RadiusY ?? first.RadiusX, second.RadiusY ?? second.RadiusX);
        var angle = MixNumbers(first.Angle, second.Angle);
        if (radiusX is null || radiusY is null || angle is null)
        {
            return null;
        }

        var usedRadiusY = first.RadiusY is null && second.RadiusY is null
            ? null
            : radiusY;
        return new CssShapeArc(radiusX, usedRadiusY, angle, MixFlags(first.IsLarge, second.IsLarge), MixFlags(first.IsClockwise, second.IsClockwise));
    }

    private bool MixFlags(bool first, bool second)
    {
        var firstPart = first
            ? _firstWeight
            : 0;
        var secondPart = second
            ? _secondWeight
            : 0;
        return firstPart + secondPart > 0;
    }
}
