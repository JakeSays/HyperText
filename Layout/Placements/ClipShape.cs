using System.Drawing;

namespace HyperText.Layout.Placements;

/// <summary>
/// An area that limits what is visible, for example because of <c>overflow: hidden</c>.
/// </summary>
public sealed class ClipShape
{
    /// <summary>
    /// The rectangle of the area, or the smallest one around <see cref="Path" />.
    /// </summary>
    public RectangleF Bounds { get; }

    /// <summary>The radii of the corners of the rectangle.</summary>
    public BoxCorners CornerRadii { get; }

    /// <summary>
    /// The exact area if it is something else than a rectangle with round corners, or null for
    /// nearly all areas.
    /// </summary>
    public ShapePath? Path { get; }

    internal ClipShape(RectangleF bounds, BoxCorners cornerRadii = default, ShapePath? path = null)
    {
        Bounds = bounds;
        CornerRadii = cornerRadii;
        Path = path;
    }
}
