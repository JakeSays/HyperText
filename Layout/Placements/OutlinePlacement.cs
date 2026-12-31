using System.Collections.Immutable;
using System.Drawing;

namespace HyperText.Layout.Placements;

/// <summary>
/// The outline of an element. It surrounds all lines of the element. If <c>outline-style</c> is
/// <c>auto</c>, it shows the element with the focus, and the application chooses the look.
/// </summary>
public sealed class OutlinePlacement : Placement
{
    /// <summary>
    /// The rectangles that the outline surrounds, on whole pixels of the screen. They can touch or
    /// overlap each other.
    /// </summary>
    public ImmutableArray<RectangleF> Rectangles { get; }

    /// <summary>
    /// The shape that the outline follows if it belongs to a part of an image map, or null for all
    /// other elements.
    /// </summary>
    public ShapePath? Path { get; }

    /// <summary>The width of the line.</summary>
    public float Width { get; }

    /// <summary>
    /// The distance between the rectangles and the inside of the line. It is negative if the
    /// outline is inside of the element.
    /// </summary>
    public float Distance { get; }

    internal OutlinePlacement(
        PlacementOwner owner,
        RectangleF bounds,
        PlacementMatrix? transform,
        ImmutableArray<RectangleF> rectangles,
        ShapePath? path,
        float width,
        float distance)
        : base(owner, bounds, transform)
    {
        Rectangles = rectangles;
        Path = path;
        Width = width;
        Distance = distance;
    }
}
