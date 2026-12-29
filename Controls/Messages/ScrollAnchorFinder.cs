using System.Runtime.CompilerServices;
using Std.Html.Css;
using Std.Html.Dom;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Inline;
using Std.Html.Layout.Positions;
using Std.Html.Layout.Styles;

namespace Std.Html.Controls.Messages;

// Finds the content that the user looks at. This is the first text that starts in the visible part of the page. If the user only sees
// images, it is the first one of them, and otherwise the box at the upper edge.
internal sealed class ScrollAnchorFinder
{
    // The visible part
    private readonly LayoutUnit _top;
    private readonly LayoutUnit _bottom;

    // The best text until now, with the block around it, and the place of the text in this block
    private LayoutText? _text;
    private BoxFragment? _textBlock;
    private PhysicalOffset _textOffset;
    private LayoutUnit _textTop = LayoutUnit.Maximum;

    private Element? _image;
    private LayoutUnit _imageTop = LayoutUnit.Maximum;

    private Element? _edgeBox;
    private LayoutUnit _edgeBoxTop = LayoutUnit.Minimum;

    private ScrollAnchorFinder(LayoutUnit top, LayoutUnit bottom)
    {
        _top = top;
        _bottom = bottom;
    }

    // The result is a letter in a text, or the start of an element that counts as a whole. It is null if the visible part is empty.
    public static DomPosition? Find(BoxFragment page, LayoutUnit top, LayoutUnit bottom)
    {
        var finder = new ScrollAnchorFinder(top, bottom);
        finder.AddBox(page, default);
        if (finder is { _text: { } text, _textBlock: { } block } && PositionFinder.FindInText(text, block, finder._textOffset) is { } position)
        {
            return position;
        }

        return (finder._image ?? finder._edgeBox) is { } element
            ? new DomPosition(element, 0)
            : null;
    }

    private void AddBox(BoxFragment box, PhysicalOffset offset)
    {
        // Boxes with a fixed place do not move with the content above them, and nobody sees the text of a closed box.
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
            AddBox(child.Fragment, offset + child.Offset);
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
                AddText(text, box, item.Rect, offset.Top + item.Rect.Top);
            }
        }
    }

    private void AddElement(Element element, bool isImage, PhysicalRect rect)
    {
        if (rect.IsEmpty)
        {
            return;
        }

        if (isImage && IsStartVisible(rect.Top) && rect.Top < _imageTop)
        {
            _image = element;
            _imageTop = rect.Top;
        }

        // The box that starts closest to the edge has the least content above the edge that can still change.
        if (rect.Top < _top && rect.Bottom > _top && rect.Top >= _edgeBoxTop)
        {
            _edgeBox = element;
            _edgeBoxTop = rect.Top;
        }
    }

    private void AddText(LayoutText text, BoxFragment block, PhysicalRect rect, LayoutUnit top)
    {
        if (!rect.IsEmpty && IsStartVisible(top) && top < _textTop)
        {
            _text = text;
            _textBlock = block;
            _textOffset = rect.Offset;
            _textTop = top;
        }
    }

    private bool IsStartVisible(LayoutUnit top)
    {
        return top >= _top && top < _bottom;
    }
}
