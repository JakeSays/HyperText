using System.Collections.Immutable;
using System.Drawing;

namespace HyperText.Layout.Placements;

/// <summary>
/// The box of an element, or a part of it: an element in a text has a box for each of its lines,
/// and a box in columns has one for each column. <see cref="Placement.Bounds" /> contains the
/// padding and the border, but not the margin.
/// </summary>
public sealed class BoxPlacement : Placement
{
    /// <summary>
    /// The widths of the border. A side is zero if the box continues there in another line or
    /// column.
    /// </summary>
    public BoxEdges Borders { get; internal set; }

    /// <summary>The widths of the padding.</summary>
    public BoxEdges Padding { get; internal set; }

    /// <summary>
    /// The radii of the corners at the outside of the border. They are already smaller than in the
    /// style sheet if the box is too small for them. At the inside, each radius is smaller by the
    /// width of the border. If such a corner is larger than the inside of the box, only a part of
    /// its curve is visible.
    /// </summary>
    public BoxCorners CornerRadii { get; internal set; }

    /// <summary>
    /// The sides that belong to the box. At the end of a line or column, the box continues, so its
    /// border, its round corners and its shadow are missing there.
    /// </summary>
    public PlacementSides Sides { get; internal set; } = PlacementSides.All;

    /// <summary>
    /// The area with the background and the border. It only differs from
    /// <see cref="Placement.Bounds" /> for a table with a caption, and for a <c>fieldset</c>
    /// element, whose border goes through its title.
    /// </summary>
    public RectangleF BorderBounds { get; internal set; }

    /// <summary>
    /// The area that the images of the background relate to, with its border. It differs from
    /// <see cref="BorderBounds" /> if the box is a part of a larger one, and for the background of
    /// the whole page.
    /// </summary>
    public RectangleF PositioningBounds { get; internal set; }

    /// <summary>
    /// The place of the title in the border of a <c>fieldset</c> element, where the border is not
    /// visible, or null for all other boxes.
    /// </summary>
    public RectangleF? BorderGap { get; internal set; }

    /// <summary>
    /// The form of the border if it is not a rectangle with round corners, or null for nearly all
    /// boxes.
    /// </summary>
    public BorderOutline? BorderOutline { get; internal set; }

    /// <summary>
    /// The area inside of the padding. For an image, it is the place of the whole image, which
    /// depends on <c>object-fit</c> and <c>object-position</c>. It can be larger than the box then,
    /// and <see cref="PageLayout.DrawingOrder" /> contains the clip.
    /// </summary>
    public RectangleF ContentBounds { get; internal set; }

    /// <summary>
    /// The absolute URI of the image that fills the content, or null if the box does not contain
    /// one. The text after a number sign can select a part of an SVG file. If the style sheet
    /// contains a gradient as the content, this is also null. <see cref="ContentBounds" /> is the
    /// place of the upright image, so the application has to turn the pixels if the EXIF data of
    /// the file contains a direction, except with <c>image-orientation: none</c>.
    /// </summary>
    public string? ImageUri { get; internal set; }

    /// <summary>
    /// The kind of form field if the box has the look of the browser, or null for all other boxes.
    /// </summary>
    public ControlKind? Control { get; internal set; }

    /// <summary>
    /// Whether the box itself is visible. This is false with <c>visibility: hidden</c>, and if an
    /// ellipsis replaces the box. Boxes in it can still be visible.
    /// </summary>
    public bool IsVisible { get; internal set; } = true;

    /// <summary>
    /// The boxes in this one, except those in its lines. A box with an absolute position is in the
    /// box that its place relates to, and a floating box is in the block that contains it.
    /// </summary>
    public ImmutableArray<BoxPlacement> Boxes { get; internal set; } = [];

    /// <summary>
    /// The lines in this box. The list is empty if the box does not contain any text or other
    /// content in lines.
    /// </summary>
    public ImmutableArray<LinePlacement> Lines { get; internal set; } = [];

    /// <summary>
    /// For an element in a line, such as <c>span</c>, the texts and boxes in it. They have the
    /// order from left to right, or from top to bottom in a vertical line. The list is empty for
    /// all other boxes.
    /// </summary>
    public ImmutableArray<Placement> Content { get; internal set; } = [];

    // The texts and boxes in the lines, with the numbers of the items in the layout. This only
    // exists while the drawing order is created.
    internal Placement?[]? Items { get; set; }

    internal BoxPlacement(PlacementOwner owner, RectangleF bounds, PlacementMatrix? transform)
        : base(owner, bounds, transform)
    {
        BorderBounds = bounds;
        PositioningBounds = bounds;
        ContentBounds = bounds;
    }
}
