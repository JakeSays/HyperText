using System.Collections.Immutable;
using System.Drawing;

namespace HyperText.Layout.Placements;

/// <summary>
/// A line of text. Its element is that of the block with the line, and its part can be
/// <c>::first-line</c>.
/// </summary>
public sealed class LinePlacement : Placement
{
    /// <summary>
    /// The place of the baseline: the vertical coordinate of a horizontal line, and the horizontal
    /// coordinate of a vertical line.
    /// </summary>
    public float Baseline { get; }

    /// <summary>
    /// The texts and boxes in the line, from left to right, or from top to bottom in a vertical
    /// line. An element such as <c>span</c> is a <see cref="BoxPlacement" /> with content of its
    /// own.
    /// </summary>
    public ImmutableArray<Placement> Content { get; internal set; } = [];

    internal LinePlacement(PlacementOwner owner, RectangleF bounds, PlacementMatrix? transform, float baseline)
        : base(owner, bounds, transform)
    {
        Baseline = baseline;
    }
}
