namespace HyperText.Layout.Paths;

// Whether a single curve is exact enough for an edge of a line.
internal enum PieceResult
{
    // The edge needs more curves.
    Split,

    // The edge is straight.
    Straight,
    Curve,
}
