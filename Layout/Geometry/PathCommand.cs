namespace HyperText.Layout.Geometry;

// What a path does next. The comments contain the number of points that belong to it.
internal enum PathCommand : byte
{
    // 1
    Move,

    // 1
    Line,

    // 3, of which the first two only bend the curve
    Curve,

    // 2: the corner of the rectangle around a quarter of an ellipse, and the end of the quarter
    Arc,

    // 0
    Close,
}
