using System.Numerics;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Pages;
using HyperText.Layout.Positions;
using HyperText.Layout.Scrolling;
using HyperText.Painting.Display;
using HyperText.Painting.Recoloring;
using HyperText.Painting.Svg;

namespace HyperText.Painting.Pages;

// The result of the layout for a certain width. Another thread can draw the display list, because
// that never changes. All other parts belong to the thread of the document.
internal sealed class RenderedPage
{
    // The areas of a page whose light colors became dark, or null
    private readonly BackdropMap? _backdrops;

    // The boxes before the layout
    public LayoutTree Tree { get; }

    // The box of the window, with all others inside it
    public BoxFragment Root { get; }

    // The size of the whole page in pixels of the screen. It can be larger than the window.
    public PhysicalSize Size { get; }

    public DisplayList DisplayList { get; }

    // The shapes of the SVG images
    public SvgPaintScene Shapes { get; }

    // Whether the colors on the screen are not those of the document.
    public bool IsRecolored => _backdrops is not null;

    // Whether all boxes have a layout for the current width of the window. Otherwise, some that the
    // user does not see still have the one for an earlier width.
    public bool IsComplete { get; }

    // The text for the selection and the search. Most pages never need it.
    public PageText Text => field ??= PageText.Create(Tree, Root, Shapes.FindTextBlocks);

    // The boxes that can scroll
    public PageScrollers Scrollers => field ??= new PageScrollers(Root);

    public RenderedPage(LaidOutPage page, PhysicalSize size, DisplayList displayList, SvgPaintScene shapes, BackdropMap? backdrops)
    {
        _backdrops = backdrops;
        Shapes = shapes;
        Tree = page.Tree;
        Root = page.Root;
        IsComplete = page.IsComplete;
        Size = size;
        DisplayList = displayList;
    }

    // Whether the user can see boxes with a layout for an earlier width.
    public bool IsOutdatedIn(PhysicalRect area)
    {
        return !IsComplete && Tree.DistantBoxes.AreOutdatedIn(Root, area);
    }

    // The color on the screen for text of a certain color at a point
    public PaintColor FindTextColor(PaintColor color, Vector2 point)
    {
        return _backdrops?.Find(point).FindTextColor(color) ?? color;
    }
}
