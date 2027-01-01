using System;
using System.Collections.Immutable;
using System.Drawing;
using HyperText.Ui.Common.Geometry;

namespace HyperText.Ui.Common.Printing;

// The places of printed pages in a preview: one below the other, and in the middle of the control
internal sealed class PreviewLayout
{
    // The empty edges on the left and on the right, or at the top and at the bottom
    private const int SideCount = 2;

    private readonly ImmutableArray<SizeF> _pageSizes;
    private readonly double _zoom;
    private readonly double _spacing;

    // The spacing is the distance between two pages, and around them.
    public PreviewLayout(ImmutableArray<SizeF> pageSizes, double zoom, double spacing)
    {
        _pageSizes = pageSizes;
        _zoom = zoom;
        _spacing = spacing;
    }

    // The zoom with which the largest page fits into an area: the whole page, or only its width
    public static double FindFittingZoom(ImmutableArray<SizeF> pageSizes, ViewSize area, double spacing, bool wholePage)
    {
        const double MinimumZoom = 0.05;
        var zoom = double.PositiveInfinity;
        foreach (var size in pageSizes)
        {
            zoom = Math.Min(zoom, (area.Width - (SideCount * spacing)) / size.Width);
            if (wholePage)
            {
                zoom = Math.Min(zoom, (area.Height - (SideCount * spacing)) / size.Height);
            }
        }

        return Math.Max(zoom, MinimumZoom);
    }

    // The size of all pages together
    public ViewSize FindSize()
    {
        var width = 0d;
        var height = _spacing;
        foreach (var size in _pageSizes)
        {
            width = Math.Max(width, size.Width * _zoom);
            height += (size.Height * _zoom) + _spacing;
        }

        return new ViewSize(width + (SideCount * _spacing), height);
    }

    // The places of all pages in a control with this width
    public ImmutableArray<ViewRect> FindPages(double controlWidth)
    {
        var pages = ImmutableArray.CreateBuilder<ViewRect>(_pageSizes.Length);
        var top = _spacing;
        foreach (var size in _pageSizes)
        {
            var width = size.Width * _zoom;
            var height = size.Height * _zoom;
            pages.Add(new ViewRect(Math.Max(_spacing, (controlWidth - width) / 2), top, width, height));
            top += height + _spacing;
        }

        return pages.MoveToImmutable();
    }

    // The number of the page at a height. The distance above a page belongs to the previous one.
    public int FindPage(double height)
    {
        var top = _spacing;
        var page = 0;
        while (page < _pageSizes.Length - 1)
        {
            top += (_pageSizes[page].Height * _zoom) + _spacing;
            if (top > height)
            {
                break;
            }

            page++;
        }

        return page;
    }
}
