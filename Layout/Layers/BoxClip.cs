using HyperText.Layout.Borders;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Layers;

// The area to which a box limits its content. Everything outside of the shape, and everything
// outside of the limit is invisible.
internal sealed class BoxClip
{
    // The shape, or a rectangle around it if the border has a form of its own
    public RoundedRect Shape { get; }

    // The border whose inner edge is the shape, or null for all usual boxes
    public BorderPath? Border { get; }

    // A second limit of the content, for example beside the scroll bars, or null
    public PaintRect? Limit { get; }

    // A rectangle around the visible area
    public PaintRect Rect => Limit ?? Shape.Rect;

    // The visible area as a single shape. Only a painter can calculate it. The result stays here,
    // because the calculation is slow.
    public RoundedRect? Area { get; set; }

    public BoxClip(RoundedRect shape, PaintRect? limit = null)
    {
        Shape = shape;
        Limit = limit;
    }

    public BoxClip(BorderPath border, PaintRect? limit = null)
        : this(new RoundedRect(limit ?? border.Inner.FindTightBounds()), limit)
    {
        Border = border;
    }
}
