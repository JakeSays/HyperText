using System.Collections.Immutable;
using System.Drawing;
using HyperText.Layout.Paths;

namespace HyperText.Layout.Placements;

/// <summary>
/// A shape of an SVG image, or the symbol of a list item. In an SVG image, the coordinates are
/// those of the image, and the groups in <see cref="PageLayout.DrawingOrder" /> contain the
/// transformations.
/// </summary>
public sealed class ShapePlacement : Placement
{
    /// <summary>
    /// The lines and curves. Rectangles, circles and all other shapes are paths, too.
    /// </summary>
    public ShapePath Path { get; }

    /// <summary>
    /// The width of the line around the shape in the same coordinates, or zero if the shape does
    /// not have one. If <c>vector-effect</c> is <c>non-scaling-stroke</c>, the unit is a CSS pixel
    /// of the page instead.
    /// </summary>
    public float StrokeWidth { get; }

    /// <summary>
    /// The lengths of the dashes and of the gaps between them, by turns, or an empty list for a
    /// line that is not interrupted. They already contain the effect of <c>pathLength</c>.
    /// </summary>
    public ImmutableArray<float> DashLengths { get; }

    /// <summary>The distance into the pattern of dashes at the start of the line.</summary>
    public float DashOffset { get; }

    // The stroke is null if the shape does not have a line around it.
    internal ShapePlacement(PlacementOwner owner, RectangleF bounds, PlacementMatrix? transform, ShapePath path, StrokeStyle? stroke = null)
        : base(owner, bounds, transform)
    {
        Path = path;
        StrokeWidth = stroke?.Width ?? 0;
        DashLengths = stroke?.Dashes ?? [];
        DashOffset = stroke?.DashOffset ?? 0;
    }
}
