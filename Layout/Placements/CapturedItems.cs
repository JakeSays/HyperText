using System.Collections.Generic;
using System.Drawing;

namespace HyperText.Layout.Placements;

// The items on one plane in space, before their place in the order of drawing is known
internal sealed class CapturedItems
{
    public List<DrawingItem> Items { get; }

    // The area on the plane, or null if the list is empty
    public RectangleF? Bounds { get; }

    // Whether the colors of some items mix with those behind them.
    public bool HasBlending { get; }

    public CapturedItems(List<DrawingItem> items, RectangleF? bounds, bool hasBlending)
    {
        Items = items;
        Bounds = bounds;
        HasBlending = hasBlending;
    }
}
