using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using System.Threading;
using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Layers;
using HyperText.Layout.Pagination;
using HyperText.Painting.Display;
using HyperText.Painting.Layers;
using HyperText.Painting.Svg;

namespace HyperText.Painting.Pages;

// Creates the display lists of printed pages. A box can hang over the end of its page, and the rest
// of it is on the next one then.
internal sealed class PagePainter
{
    private readonly SvgPaintScene _shapes;
    private readonly ImmutableArray<PageFragment> _pages;

    // For each page, the others that contain layers of its absolute boxes. The list is empty if the
    // document does not have such boxes.
    private readonly ImmutableArray<SortedSet<int>> _links;
    private readonly List<DisplayList> _contents = [];
    private readonly List<PaintRect> _bounds = [];

    // The size of the document element with all its parts, or null if it does not have a box
    private PhysicalSize? _rootSize;

    // The distance from the start of the first page to the document element. Only a header above it
    // counts, as in Chrome.
    private LayoutUnit _rootStart;

    private PagePainter(SvgPaintScene shapes, ImmutableArray<PageFragment> pages)
    {
        _shapes = shapes;
        _pages = pages;
        _links = pages.Any(static page => page.Content.HasPostponedBoxes)
            ? LinkedPages.Find(pages)
            : [];
        MeasureRoot();
    }

    public static ImmutableArray<PrintedPage> Paint(SvgPaintScene shapes, PageSequence sequence, CancellationToken cancellationToken)
    {
        var painter = new PagePainter(shapes, sequence.Pages);
        foreach (var page in sequence.Pages)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var content = DocumentPainter.PaintPages(shapes, painter.CreateLayers(page, [page.Index]));
            painter._contents.Add(content);
            painter._bounds.Add(DisplayListMeasurer.Measure(content));
        }

        var linkTargets = LinkTargetFinder.Find(shapes.Tree.Document, sequence.Pages, painter._contents);
        var pages = ImmutableArray.CreateBuilder<PrintedPage>(sequence.Pages.Length);
        foreach (var page in sequence.Pages)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var printedPage = new PrintedPage(page.PaperSize, painter.Paint(page), [.. linkTargets[page.Index]]);
            pages.Add(painter.Rotate(printedPage, page.Style.Column.PageOrientation));
        }

        return pages.MoveToImmutable();
    }

    // The content area of the page. What only touches it from outside does not count.
    private static PaintRect FindVisibleArea(PageFragment page)
    {
        const float Tolerance = 1 / 128f;
        return PaintRect.FromExactRect(new PhysicalRect(default, page.Content.Size)).Expand(-Tolerance);
    }

    // The place of the content of another page, as if the document were a single long page
    private static PhysicalOffset FindOffset(PageFragment page, PageFragment other)
    {
        if (page == other)
        {
            return default;
        }

        var direction = page.Content.Style.Direction;
        var offset = new LogicalOffset(LayoutUnit.Zero, other.PreviousBlockSize - page.PreviousBlockSize);
        return direction.ToPhysical(new LogicalRect(offset, direction.ToLogical(other.Content.Size)), page.Content.Size).Offset;
    }

    // A header above the document also has a root, but this belongs to another tree.
    private void MeasureRoot()
    {
        foreach (var page in _pages)
        {
            foreach (var child in page.Content.Children)
            {
                if (child.Fragment.Node is LayoutBox { IsDocumentElement: true } box && box.Tree == page.Content.Node.Tree)
                {
                    _rootSize = BoxParts.FindWholeSize(child.Fragment);
                    _rootStart = box.Tree.Header is null
                        ? LayoutUnit.Zero
                        : page.PreviousBlockSize + child.Offset.Top;
                    return;
                }
            }
        }
    }

    // The property "page-orientation" turns a finished page, for example because of a wide table.
    // The paper turns together with it.
    private PrintedPage Rotate(PrintedPage page, CssValueKeyword orientation)
    {
        const float QuarterTurn = MathF.PI / 2;
        if (orientation is CssValueKeyword.Upright)
        {
            return page;
        }

        var turn = orientation is CssValueKeyword.RotateRight
            ? Matrix3x2.CreateRotation(QuarterTurn) * Matrix3x2.CreateTranslation(page.Size.Height.ToSingle(), 0)
            : Matrix3x2.CreateRotation(-QuarterTurn) * Matrix3x2.CreateTranslation(0, page.Size.Width.ToSingle());
        var list = new DisplayListBuilder(_shapes.Limits);
        list.Transform(new Matrix4x4(turn));
        list.Add(page.DisplayList);
        var targets = page.LinkTargets.Select(target => new LinkTarget(target.Name, Vector2.Transform(target.Point, turn)));
        return new PrintedPage(new PhysicalSize(page.Size.Height, page.Size.Width), list.Build(), [.. targets]);
    }

    private DisplayList Paint(PageFragment page)
    {
        var list = new DisplayListBuilder(_shapes.Limits);
        DocumentPainter.PaintPageBox(list, _shapes, page, FindRootRect(page));
        var visiblePages = FindVisiblePages(page);
        if (visiblePages.Count > 0)
        {
            list.Save();
            list.Clip(PaintRect.FromExactRect(page.ContentRect));
            list.Transform(page.CreateContentTransform());
            var isAlone = visiblePages.Count == 1 && visiblePages.Contains(page.Index);
            var content = isAlone
                ? _contents[page.Index]
                : DocumentPainter.PaintPages(_shapes, CreateLayers(page, visiblePages), new PhysicalRect(default, page.Content.Size));
            list.Add(DisplayListTrimmer.Trim(content, FindVisibleArea(page)));
            list.Restore();
        }

        return list.Build();
    }

    // The place for the background of the document. Its images continue those of the page before.
    private PhysicalRect? FindRootRect(PageFragment page)
    {
        if (_rootSize is not { } size)
        {
            return null;
        }

        var direction = page.Content.Style.Direction;
        var start = _rootStart - page.PreviousBlockSize;
        if (direction.IsHorizontal)
        {
            return new PhysicalRect(new PhysicalOffset(LayoutUnit.Zero, start), size);
        }

        // Chrome does not turn the images around if the document goes from the right to the left.
        var left = direction.HasReversedBlocks
            ? page.PreviousBlockSize + page.Content.Size.Width - _pages[0].Content.Size.Width
            : start;
        return new PhysicalRect(new PhysicalOffset(left, LayoutUnit.Zero), size);
    }

    // The page itself, and all others that something hangs over from
    private SortedSet<int> FindVisiblePages(PageFragment page)
    {
        var numbers = new SortedSet<int>();
        var area = FindVisibleArea(page);
        for (var i = 0; i < _pages.Length; i++)
        {
            // The areas of links are not visible, but the page itself needs them.
            var offset = FindOffset(page, _pages[i]);
            var isVisible = i == page.Index
                ? !_contents[i].Steps.IsEmpty
                : _bounds[i].Move(offset.Left.ToSingle(), offset.Top.ToSingle()).Intersects(area);
            if (isVisible)
            {
                numbers.Add(i);
            }
        }

        return numbers;
    }

    // The contents of the pages in the coordinates of one of them, together with the pages that
    // they need for their layers.
    private List<PaintLayer> CreateLayers(PageFragment page, SortedSet<int> numbers)
    {
        var allNumbers = numbers;
        if (!_links.IsEmpty)
        {
            allNumbers = [.. numbers, .. numbers.SelectMany(number => _links[number])];
        }

        var layers = new List<PaintLayer>();
        foreach (var number in allNumbers)
        {
            layers.Add(new PaintLayer(_pages[number].Content, FindOffset(page, _pages[number]), null, null));
        }

        return layers;
    }
}
