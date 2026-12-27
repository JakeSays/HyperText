using Std.Html.Layout.Geometry;
using Std.Html.Painting.Boxes;

namespace Std.Html.Painting.Backgrounds;

// The place of a background. The images can relate to another box than the one that is filled: the background of a table row is
// drawn in its cells, and an inline element in several lines has a single background for all of them.
internal readonly struct BackgroundArea
{
    // The box that is filled, including its border
    public PhysicalRect PaintRect { get; }

    // The box that the images relate to
    public PhysicalRect PositioningRect { get; }

    public PhysicalStrut Borders { get; }

    public PhysicalStrut Padding { get; }

    // The sides that belong to this part of the box
    public BoxSides Sides { get; }

    // Whether the images fit exactly between the borders. This is only possible if both areas are the same.
    public bool FollowsBorders { get; }

    public BackgroundArea(PhysicalRect rect, PhysicalStrut borders, PhysicalStrut padding, BoxSides sides = BoxSides.All)
        : this(rect, rect, borders, padding, sides, true)
    {
    }

    public BackgroundArea(
        PhysicalRect paintRect,
        PhysicalRect positioningRect,
        PhysicalStrut borders,
        PhysicalStrut padding,
        BoxSides sides,
        bool followsBorders)
    {
        PaintRect = paintRect;
        PositioningRect = positioningRect;
        Borders = borders;
        Padding = padding;
        Sides = sides;
        FollowsBorders = followsBorders;
    }
}
