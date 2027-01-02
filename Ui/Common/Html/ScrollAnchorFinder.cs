using System.Runtime.CompilerServices;
using HyperText.Css;
using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Styles;

namespace HyperText.Ui.Common.Html;

// Finds the content that the user looks at. This is the first text that starts in the visible part
// of the page. If the user only sees images, it is the first one of them, and otherwise the box at
// the upper edge.
internal sealed class ScrollAnchorFinder
{
    // The visible part
    private readonly LayoutUnit _top;
    private readonly LayoutUnit _bottom;
    private readonly VerticalRange _range;

    // Where the best text until now starts
    private DomPosition? _text;
    private LayoutUnit _textTop = LayoutUnit.Maximum;

    private Element? _image;
    private LayoutUnit _imageTop = LayoutUnit.Maximum;

    private Element? _edgeBox;
    private LayoutUnit _edgeBoxTop = LayoutUnit.Minimum;

    private ScrollAnchorFinder(LayoutUnit top, LayoutUnit bottom)
    {
        _top = top;
        _bottom = bottom;
        _range = new VerticalRange(top, bottom);
    }

    // The result is a letter in a text, or the start of an element that counts as a whole. It is
    // null if the visible part is empty.
    public static DomPosition? Find(BoxFragment page, LayoutUnit top, LayoutUnit bottom, out LayoutUnit place)
    {
        var finder = new ScrollAnchorFinder(top, bottom);
        finder.AddBox(page, default);
        if (finder._text is { } text)
        {
            place = finder._textTop;
            return text;
        }

        if (finder._image is { } image)
        {
            place = finder._imageTop;
            return new DomPosition(image, 0);
        }

        place = finder._edgeBoxTop;
        return finder._edgeBox is { } box
            ? new DomPosition(box, 0)
            : null;
    }

    private void AddBox(BoxFragment box, PhysicalOffset offset)
    {
        // Boxes with a fixed place do not move with the content above them, and nobody sees the
        // text of a closed box.
        var isClosed = box.Style.HasClippedOverflow && box.Size.IsEmpty;
        if (box.Node.IsAbsolute || isClosed || !RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        if (box.Node is { Source: Element element, PseudoElement: null })
        {
            AddElement(element, box.Node is LayoutReplaced, new PhysicalRect(offset, box.Size));
        }

        if (box is { Scroll.CanMoveVertically: true, Style.Box.OverflowY: CssValueKeyword.Auto or CssValueKeyword.Scroll })
        {
            // The content of the box moves on its own.
            return;
        }

        foreach (var child in box.Children)
        {
            var childOffset = offset + child.Offset;
            if (_range.CanContain(child.Fragment, childOffset.Top))
            {
                AddBox(child.Fragment, childOffset);
            }
        }

        foreach (var item in box.Lines)
        {
            if (item.IsHidden)
            {
                continue;
            }

            if (item.Box is { IsInlineBox: false } innerBox)
            {
                AddBox(innerBox, offset + item.Rect.Offset);
            }
            else if (item is { Kind: LineItemKind.Text, Node: LayoutText { Source: Text, PseudoElement: null } text })
            {
                AddText(text, box, item, offset.Top + item.Rect.Top);
            }
        }
    }

    private void AddElement(Element element, bool isImage, PhysicalRect rect)
    {
        if (rect.IsEmpty)
        {
            return;
        }

        if (isImage && IsStartVisible(rect.Top) && rect.Top < _imageTop && element.IsConnected)
        {
            _image = element;
            _imageTop = rect.Top;
        }

        // The box that starts closest to the edge has the least content above the edge that can
        // still change.
        if (rect.Top < _top && rect.Bottom > _top && rect.Top >= _edgeBoxTop && element.IsConnected)
        {
            _edgeBox = element;
            _edgeBoxTop = rect.Top;
        }
    }

    // The host can already have removed the text from the document.
    private void AddText(LayoutText text, BoxFragment block, LineItem item, LayoutUnit top)
    {
        if (!item.Rect.IsEmpty
            && IsStartVisible(top)
            && top < _textTop
            && text.Source is { IsConnected: true }
            && ScrollAnchorLocator.FindStart(block, item) is { } start)
        {
            _text = start;
            _textTop = top;
        }
    }

    private bool IsStartVisible(LayoutUnit top)
    {
        return top >= _top && top < _bottom;
    }
}
