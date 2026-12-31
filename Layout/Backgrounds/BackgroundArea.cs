using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Backgrounds;

// The place of a background. The images can relate to another box than the one that is filled: the
// background of a table row is drawn in its cells, and an inline element in several lines has a
// single background for all of them.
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

    // For a box that can scroll, everything that the user can scroll to, together with a border
    // around it. Images can move with it.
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

    // The background of a box. It continues that of the previous page, unless every part looks like
    // a box of its own. The rectangle does not contain the captions of a table.
    public static BackgroundArea Create(BoxFragment box, PhysicalRect rect)
    {
        if (BoxParts.IsWhole(box))
        {
            return new BackgroundArea(rect, box.Borders, box.Padding);
        }

        var positioningRect = box.Node is LayoutTable table
            ? BoxParts.FindWholeTableRect(table, box, rect)
            : BoxParts.FindWholeRect(box, rect.Offset);
        if (box.Style.Border.BoxDecorationBreak is not CssValueKeyword.Slice)
        {
            positioningRect.Offset = rect.Offset;
        }

        return new BackgroundArea(rect, positioningRect, box.Borders, box.Padding, BoxParts.FindSides(box), BackgroundAreaKind.Part);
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
