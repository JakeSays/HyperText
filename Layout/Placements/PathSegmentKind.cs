namespace HyperText.Layout.Placements;

/// <summary>What a segment of a <see cref="ShapePath" /> does.</summary>
public enum PathSegmentKind
{
    /// <summary>
    /// Starts a new part of the path at the end point. Nothing connects it with the previous part.
    /// </summary>
    Move,

    /// <summary>A straight line to the end point.</summary>
    Line,

    /// <summary>A cubic Bézier curve to the end point, with two control points.</summary>
    Curve,

    /// <summary>
    /// A straight line back to the start of the current part, which is closed then. The end point
    /// is this start.
    /// </summary>
    Close,
}
