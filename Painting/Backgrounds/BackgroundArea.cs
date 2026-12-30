using HyperText.Layout.Geometry;
using HyperText.Painting.Boxes;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Backgrounds;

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

    public BackgroundAreaKind Kind { get; }

    // For a box that can scroll, everything that the user can scroll to, together with a border around it. Images can move with it.
    public PhysicalRect? ScrolledContent { get; }

    // The part of the box that displays this content
    public RoundedRect ScrollClip { get; }

    public BackgroundArea(PhysicalRect rect, PhysicalStrut borders, PhysicalStrut padding, BoxSides sides = BoxSides.All)
        : this(rect, rect, borders, padding, sides, BackgroundAreaKind.Box)
    {
    }

    public BackgroundArea(
        PhysicalRect paintRect,
        PhysicalRect positioningRect,
        PhysicalStrut borders,
        PhysicalStrut padding,
        BoxSides sides,
        BackgroundAreaKind kind)
        : this(paintRect, positioningRect, borders, padding, sides, kind, null, default)
    {
    }

    private BackgroundArea(
        PhysicalRect paintRect,
        PhysicalRect positioningRect,
        PhysicalStrut borders,
        PhysicalStrut padding,
        BoxSides sides,
        BackgroundAreaKind kind,
        PhysicalRect? scrolledContent,
        RoundedRect scrollClip)
    {
        PaintRect = paintRect;
        PositioningRect = positioningRect;
        Borders = borders;
        Padding = padding;
        Sides = sides;
        Kind = kind;
        ScrolledContent = scrolledContent;
        ScrollClip = scrollClip;
    }

    // The same images in another rectangle
    public BackgroundArea WithPaintRect(PhysicalRect paintRect)
    {
        return new BackgroundArea(paintRect, PositioningRect, Borders, Padding, Sides, Kind, ScrolledContent, ScrollClip);
    }

    public BackgroundArea WithScrolledContent(PhysicalRect scrolledContent, RoundedRect scrollClip)
    {
        return new BackgroundArea(PaintRect, PositioningRect, Borders, Padding, Sides, Kind, scrolledContent, scrollClip);
    }

    // The same place, but the images continue below the border, because it does not cover them.
    public BackgroundArea SeparateFromBorder()
    {
        return Kind is BackgroundAreaKind.Box
            ? new BackgroundArea(PaintRect, PositioningRect, Borders, Padding, Sides, BackgroundAreaKind.Part, ScrolledContent, ScrollClip)
            : this;
    }
}
