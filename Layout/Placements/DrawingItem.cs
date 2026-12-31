using System.Drawing;

namespace HyperText.Layout.Placements;

/// <summary>
/// Something visible on a page. The items of <see cref="PageLayout.DrawingOrder" /> are in the
/// order for drawing.
/// </summary>
public readonly struct DrawingItem
{
    /// <summary>What the item is.</summary>
    public DrawingItemKind Kind { get; }

    /// <summary>
    /// The place of the item. The type of the object depends on <see cref="Kind" />.
    /// </summary>
    public Placement Placement { get; }

    /// <summary>
    /// The parts of a box that the item consists of. The value is <see cref="DrawnParts.None" />
    /// for all items that are not a box or a form field.
    /// </summary>
    /// <remarks>
    /// The background of a table row is only visible in its cells, so each cell has an item with
    /// this part. The same applies to columns and to sections such as <c>tbody</c>. The box of such
    /// an item has the element of the row, but the area of the cell, and
    /// <see cref="BoxPlacement.PositioningBounds" /> is the whole row.
    /// </remarks>
    public DrawnParts Parts { get; }

    /// <summary>
    /// The smallest rectangle around the place of the item. Shadows can be outside of it.
    /// </summary>
    public RectangleF Bounds => Placement.Bounds;

    /// <summary>The box, or null if the item belongs to something else.</summary>
    public BoxPlacement? Box => Placement as BoxPlacement;

    /// <summary>The text, or null if the item is something else.</summary>
    public TextPlacement? Text => Placement as TextPlacement;

    /// <summary>The line, or null if the item is something else.</summary>
    public RulePlacement? Rule => Placement as RulePlacement;

    /// <summary>The shape, or null if the item is something else.</summary>
    public ShapePlacement? Shape => Placement as ShapePlacement;

    /// <summary>The scroll bar, or null if the item is something else.</summary>
    public ScrollBarPlacement? ScrollBar => Placement as ScrollBarPlacement;

    /// <summary>The outline, or null if the item is something else.</summary>
    public OutlinePlacement? Outline => Placement as OutlinePlacement;

    /// <summary>The group, or null if the item is neither the start nor the end of one.</summary>
    public GroupPlacement? Group => Placement as GroupPlacement;

    internal DrawingItem(DrawingItemKind kind, Placement placement, DrawnParts parts = DrawnParts.None)
    {
        Kind = kind;
        Placement = placement;
        Parts = parts;
    }
}
