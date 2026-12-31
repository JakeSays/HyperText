using System.Numerics;

namespace HyperText.Layout.Paths;

// A line or curve of a path together with its start
internal readonly struct CurveSegment
{
    public CurveCommand Command { get; }

    public Vector2 Start { get; }

    // The only control point of a curve, or the first one
    public Vector2 Control1 { get; }

    public Vector2 Control2 { get; }

    public Vector2 End { get; }

    // The weight of the control point in a conic curve
    public float Weight { get; }

    // Whether the segment does not lead anywhere.
    public bool IsPoint => Start == End
        && (Command is CurveCommand.Line || Start == Control1)
        && (Command is not CurveCommand.Cubic || Start == Control2);

    public CurveSegment(CurveCommand command, Vector2 start, Vector2 end)
        : this(command, start, default, default, end)
    {
    }

    public CurveSegment(CurveCommand command, Vector2 start, Vector2 control1, Vector2 control2, Vector2 end, float weight = 1)
    {
        Command = command;
        Start = start;
        Control1 = control1;
        Control2 = control2;
        End = end;
        Weight = weight;
    }

    // The same segment from another start
    public CurveSegment WithStart(Vector2 start)
    {
        return new CurveSegment(Command, start, Control1, Control2, End, Weight);
    }

    public QuadraticCurve ToQuadratic()
    {
        return new QuadraticCurve(Start, Control1, End);
    }

    public ConicCurve ToConic()
    {
        return new ConicCurve(Start, Control1, End, Weight);
    }

    public CubicCurve ToCubic()
    {
        return new CubicCurve(Start, Control1, Control2, End);
    }
}
