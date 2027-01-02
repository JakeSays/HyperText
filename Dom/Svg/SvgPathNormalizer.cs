using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Dom.Geometry;

namespace HyperText.Dom.Svg;

/// <summary>
/// Calculates a simple form of a path: only the commands <c>M</c>, <c>L</c>, <c>C</c> and <c>Z</c>
/// with absolute coordinates.
/// </summary>
public sealed class SvgPathNormalizer
{
    private const char Start = 'M';
    private const char Line = 'L';
    private const char Curve = 'C';

    private readonly List<SvgPathSegment> _output = [];
    private DomPoint _current;
    private DomPoint _start;

    // The last control point of the previous curve. The next smooth curve continues in the same
    // direction.
    private DomPoint _control;
    private char _previousKind;

    private SvgPathNormalizer()
    {
    }

    /// <summary>Calculates the simple form.</summary>
    /// <param name="segments">
    /// The commands, for example from <see cref="SvgPathSegment.ParseList(string)" />.
    /// </param>
    /// <returns>The commands of the same path in its simple form.</returns>
    public static ImmutableArray<SvgPathSegment> Normalize(ImmutableArray<SvgPathSegment> segments)
    {
        var normalizer = new SvgPathNormalizer();
        foreach (var segment in segments)
        {
            normalizer.Add(segment);
        }

        return [.. normalizer._output];
    }

    // The result has one entry for each command, because an arc can become several curves.
    internal static List<ImmutableArray<SvgPathSegment>> NormalizeEach(ImmutableArray<SvgPathSegment> segments)
    {
        var normalizer = new SvgPathNormalizer();
        var results = new List<ImmutableArray<SvgPathSegment>>(segments.Length);
        foreach (var segment in segments)
        {
            normalizer.Add(segment);
            results.Add([.. normalizer._output]);
            normalizer._output.Clear();
        }

        return results;
    }

    private void Add(SvgPathSegment segment)
    {
        // The origin of relative coordinates.
        var origin = segment.IsRelative
            ? _current
            : default;
        var values = segment.Values;
        switch (segment.Kind)
        {
            case 'M':
                _current = GetPoint(values, 0, origin);
                _start = _current;
                _output.Add(new SvgPathSegment(Start, [_current.X, _current.Y]));
                break;
            case 'L':
                AddLine(GetPoint(values, 0, origin));
                break;
            case 'H':
                AddLine(new DomPoint(origin.X + values[0], _current.Y));
                break;
            case 'V':
                AddLine(new DomPoint(_current.X, origin.Y + values[0]));
                break;
            case 'C':
                AddCurve(GetPoint(values, 0, origin), GetPoint(values, 2, origin), GetPoint(values, 4, origin));
                break;
            case 'S':
                AddCurve(GetNextControl(_previousKind is 'C' or 'S'), GetPoint(values, 0, origin), GetPoint(values, 2, origin));
                break;
            case 'Q':
                AddQuadraticCurve(GetPoint(values, 0, origin), GetPoint(values, 2, origin));
                break;
            case 'T':
                AddQuadraticCurve(GetNextControl(_previousKind is 'Q' or 'T'), GetPoint(values, 0, origin));
                break;
            case 'A':
                AddArc(values, GetPoint(values, 5, origin));
                break;
            case 'Z':
                _current = _start;
                _output.Add(new SvgPathSegment('Z', []));
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(segment), segment, "The command is unknown.");
        }

        _previousKind = segment.Kind;
    }

    private static DomPoint GetPoint(ImmutableArray<double> values, int index, DomPoint origin)
    {
        return new DomPoint(origin.X + values[index], origin.Y + values[index + 1]);
    }

    private DomPoint GetNextControl(bool followsCurve)
    {
        return followsCurve
            ? new DomPoint((2 * _current.X) - _control.X, (2 * _current.Y) - _control.Y)
            : _current;
    }

    private void AddLine(DomPoint end)
    {
        _output.Add(new SvgPathSegment(Line, [end.X, end.Y]));
        _current = end;
    }

    private void AddCurve(DomPoint control1, DomPoint control2, DomPoint end)
    {
        _output.Add(new SvgPathSegment(Curve, [control1.X, control1.Y, control2.X, control2.Y, end.X, end.Y]));
        _control = control2;
        _current = end;
    }

    private void AddQuadraticCurve(DomPoint control, DomPoint end)
    {
        // The control points of the same curve in its cubic form.
        var control1 = new DomPoint((_current.X + (2 * control.X)) / 3, (_current.Y + (2 * control.Y)) / 3);
        var control2 = new DomPoint((end.X + (2 * control.X)) / 3, (end.Y + (2 * control.Y)) / 3);
        AddCurve(control1, control2, end);
        _control = control;
    }

    // The formulas are those of the SVG standard, section "Elliptical arc implementation notes".
    private void AddArc(ImmutableArray<double> values, DomPoint end)
    {
        if (end == _current)
        {
            return;
        }

        var radiusX = Math.Abs(values[0]);
        var radiusY = Math.Abs(values[1]);
        if (radiusX == 0 || radiusY == 0)
        {
            AddLine(end);
            return;
        }

        // In these coordinates, the ellipse is a circle with the radius 1.
        var angle = values[2];
        var toCircle = DomMatrix.Identity.Scale(1 / radiusX, 1 / radiusY).Rotate(-angle);
        var start = toCircle.TransformPoint(_current);
        var target = toCircle.TransformPoint(end);
        var differenceX = target.X - start.X;
        var differenceY = target.Y - start.Y;
        var squaredDistance = (differenceX * differenceX) + (differenceY * differenceY);

        // If the ellipse is too small, it grows until both points are on it.
        var growth = Math.Max(1, Math.Sqrt(squaredDistance) / 2);
        var isLarge = values[3] != 0;
        var isClockwise = values[4] != 0;
        var centerDistance = Math.Sqrt(Math.Max(0, ((growth * growth) / squaredDistance) - 0.25));
        var side = isLarge == isClockwise
            ? -centerDistance
            : centerDistance;
        var centerX = ((start.X + target.X) / 2) - (side * differenceY);
        var centerY = ((start.Y + target.Y) / 2) + (side * differenceX);
        var startAngle = Math.Atan2(start.Y - centerY, start.X - centerX);
        var endAngle = Math.Atan2(target.Y - centerY, target.X - centerX);
        var sweep = endAngle - startAngle;
        if (isClockwise && sweep < 0)
        {
            sweep += Math.Tau;
        }
        else if (!isClockwise && sweep > 0)
        {
            sweep -= Math.Tau;
        }

        var fromCircle = DomMatrix.Identity
            .Rotate(angle)
            .Scale(radiusX, radiusY)
            .Translate(centerX, centerY)
            .Scale(growth);
        AddArcCurves(fromCircle, startAngle, sweep, end);
    }

    // One curve is accurate enough for a quarter of the circle.
    private void AddArcCurves(DomMatrix fromCircle, double startAngle, double sweep, DomPoint end)
    {
        const double MaximumSweep = Math.PI / 2;

        // An inaccurate angle must not lead to an additional curve that is almost empty.
        const double Tolerance = 1e-9;
        var count = Math.Max(1, (int)Math.Ceiling((Math.Abs(sweep) / MaximumSweep) - Tolerance));
        var step = sweep / count;
        var controlDistance = 4 * Math.Tan(step / 4) / 3;
        for (var i = 0; i < count; i++)
        {
            var angle = startAngle + (i * step);
            var nextAngle = angle + step;
            var control1 = new DomPoint(Math.Cos(angle) - (controlDistance * Math.Sin(angle)), Math.Sin(angle) + (controlDistance * Math.Cos(angle)));
            var control2 = new DomPoint(Math.Cos(nextAngle) + (controlDistance * Math.Sin(nextAngle)), Math.Sin(nextAngle) - (controlDistance * Math.Cos(nextAngle)));
            var curveEnd = i == count - 1
                ? end
                : fromCircle.TransformPoint(new(Math.Cos(nextAngle), Math.Sin(nextAngle)));
            AddCurve(fromCircle.TransformPoint(control1), fromCircle.TransformPoint(control2), curveEnd);
        }
    }
}
