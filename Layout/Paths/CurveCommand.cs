namespace HyperText.Layout.Paths;

// The kinds of lines and curves for calculations. A path for drawing has fewer of them.
internal enum CurveCommand : byte
{
    Move,
    Line,

    // A curve with one control point
    Quadratic,

    // A curve with one control point and a weight, such as a part of an ellipse
    Conic,

    // A curve with two control points
    Cubic,
    Close,
}
