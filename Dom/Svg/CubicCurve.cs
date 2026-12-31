using System;
using HyperText.Dom.Geometry;

namespace HyperText.Dom.Svg;

// A cubic Bézier curve. A line is one too, with the control points at its ends.
internal readonly struct CubicCurve
{
    // The length of a part is accurate enough if the way around the control points is not much
    // longer than the direct one.
    private const double Tolerance = 1e-6;
    private const int MaximumDepth = 20;

    public DomPoint Start { get; }

    public DomPoint Control1 { get; }

    public DomPoint Control2 { get; }

    public DomPoint End { get; }

    public CubicCurve(DomPoint start, DomPoint control1, DomPoint control2, DomPoint end)
    {
        Start = start;
        Control1 = control1;
        Control2 = control2;
        End = end;
    }

    public double GetLength()
    {
        return GetLength(MaximumDepth);
    }

    // The distance follows the curve, and must not be greater than its length.
    public DomPoint GetPointAtLength(double distance)
    {
        var curve = this;
        var rest = distance;
        for (var depth = MaximumDepth; depth > 0; depth--)
        {
            var chord = GetDistance(curve.Start, curve.End);
            if (curve.IsFlat(chord))
            {
                return chord == 0
                    ? curve.Start
                    : Interpolate(curve.Start, curve.End, Math.Min(rest / chord, 1));
            }

            curve.Split(out var first, out var second);
            var firstLength = first.GetLength(depth - 1);
            if (rest <= firstLength)
            {
                curve = first;
            }
            else
            {
                rest -= firstLength;
                curve = second;
            }
        }

        return curve.Start;
    }

    private static double GetDistance(DomPoint first, DomPoint second)
    {
        return Math.Sqrt(Math.Pow(second.X - first.X, 2) + Math.Pow(second.Y - first.Y, 2));
    }

    private static DomPoint Interpolate(DomPoint first, DomPoint second, double position)
    {
        return new DomPoint(first.X + ((second.X - first.X) * position), first.Y + ((second.Y - first.Y) * position));
    }

    private double GetLength(int depth)
    {
        var chord = GetDistance(Start, End);
        if (depth == 0 || IsFlat(chord))
        {
            return chord;
        }

        Split(out var first, out var second);
        return first.GetLength(depth - 1) + second.GetLength(depth - 1);
    }

    private bool IsFlat(double chord)
    {
        var outerLength = GetDistance(Start, Control1) + GetDistance(Control1, Control2) + GetDistance(Control2, End);
        return outerLength - chord <= Tolerance * outerLength;
    }

    private void Split(out CubicCurve first, out CubicCurve second)
    {
        const double Half = 0.5;
        var startControl = Interpolate(Start, Control1, Half);
        var middleControl = Interpolate(Control1, Control2, Half);
        var endControl = Interpolate(Control2, End, Half);
        var firstControl = Interpolate(startControl, middleControl, Half);
        var secondControl = Interpolate(middleControl, endControl, Half);
        var middle = Interpolate(firstControl, secondControl, Half);
        first = new CubicCurve(Start, startControl, firstControl, middle);
        second = new CubicCurve(middle, secondControl, endControl, End);
    }
}
