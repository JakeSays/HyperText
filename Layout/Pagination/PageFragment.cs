using System.Collections.Immutable;
using System.Numerics;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Style;

namespace HyperText.Layout.Pagination;

// A printed page. The document and the border of the page have a scale of their own, and everything
// else is in CSS pixels of the paper.
internal sealed class PageFragment
{
    private readonly PhysicalRect _rect;
    private readonly PhysicalOffset _contentOffset;

    // The number of the page, starting with 0
    public int Index { get; }

    // The name from the property "page", or null
    public string? Name { get; }

    // The style of the page before anything shrinks
    public ComputedStyle Style { get; }

    public PhysicalSize PaperSize { get; }

    public PhysicalStrut Margins { get; }

    // The boxes in the margins, in the order of drawing. They can contain the number of pages, so
    // they come after the layout of all pages.
    public ImmutableArray<FragmentLink> MarginBoxes { get; set; } = [];

    // The empty box with the border of the page
    public BoxFragment Border { get; }

    // The part of the document that is on the page. The fragment is that of the window.
    public BoxFragment Content { get; }

    // How much of the document is on earlier pages, in its own scale. Boxes that hang over the end
    // of a page can appear on this one.
    public LayoutUnit PreviousBlockSize { get; }

    // How many pixels of the paper a pixel of the document has.
    public float Scale { get; }

    public PageFragment(
        int index,
        string? name,
        ComputedStyle style,
        PagePlacement placement,
        PageBox box,
        BoxFragment content,
        LayoutUnit previousBlockSize,
        float scale)
    {
        _rect = placement.Rect;
        _contentOffset = box.GetContentOffset();
        Index = index;
        Name = name;
        Style = style;
        PaperSize = placement.PaperSize;
        Margins = placement.Margins;
        Border = box.CreateFragment();
        Content = content;
        PreviousBlockSize = previousBlockSize;
        Scale = scale;
    }

    // The place of the whole paper in the coordinates of the box with the border
    public PhysicalRect PaperRect => new(
        new PhysicalOffset(-_rect.Left.Scale(1 / Scale), -_rect.Top.Scale(1 / Scale)),
        new PhysicalSize(PaperSize.Width.Scale(1 / Scale), PaperSize.Height.Scale(1 / Scale)));

    // The room for the document in the coordinates of the paper. Nothing of the document is visible
    // outside.
    public PhysicalRect ContentRect
    {
        get
        {
            var offset = new PhysicalOffset(_rect.Left + _contentOffset.Left.Scale(Scale), _rect.Top + _contentOffset.Top.Scale(Scale));
            return new PhysicalRect(offset, new PhysicalSize(Content.Size.Width.Scale(Scale), Content.Size.Height.Scale(Scale)));
        }
    }

    // From the coordinates of the box with the border to those of the paper
    public Matrix4x4 CreateBorderTransform()
    {
        return Matrix4x4.CreateScale(Scale, Scale, 1) * Matrix4x4.CreateTranslation(_rect.Left.ToSingle(), _rect.Top.ToSingle(), 0);
    }

    // From the coordinates of the document to those of the paper
    public Matrix4x4 CreateContentTransform()
    {
        return Matrix4x4.CreateTranslation(_contentOffset.Left.ToSingle(), _contentOffset.Top.ToSingle(), 0) * CreateBorderTransform();
    }
}
