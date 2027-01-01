using System.Runtime.CompilerServices;
using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;

namespace HyperText.Ui.Common.Html;

// Finds the place of a scroll anchor on another page.
internal sealed class ScrollAnchorLocator
{
    private readonly DomPosition _position;

    private ScrollAnchorLocator(DomPosition position)
    {
        _position = position;
    }

    // The result is null if the page does not display the content anymore.
    public static LayoutUnit? FindTop(BoxFragment page, DomPosition position)
    {
        return new ScrollAnchorLocator(position).FindInBox(page, default);
    }

    private LayoutUnit? FindInBox(BoxFragment box, PhysicalOffset offset)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return null;
        }

        if (_position.Node is Element && box.Node.PseudoElement is null && box.Node.Source == _position.Node)
        {
            return offset.Top;
        }

        foreach (var child in box.Children)
        {
            if (FindInBox(child.Fragment, offset + child.Offset) is { } top)
            {
                return top;
            }
        }

        return FindInLines(box, offset);
    }

    private LayoutUnit? FindInLines(BoxFragment box, PhysicalOffset offset)
    {
        // A text can have several lines. The last one that does not start after the position
        // contains it.
        LayoutUnit? textTop = null;
        foreach (var item in box.Lines)
        {
            if (item.Box is { IsInlineBox: false } innerBox)
            {
                if (FindInBox(innerBox, offset + item.Rect.Offset) is { } top)
                {
                    return top;
                }
            }
            else if (item is { Kind: LineItemKind.Text, Node: LayoutText { PseudoElement: null } text } && text.Source == _position.Node)
            {
                var startsBefore = FindStart(box, item) is { } start && start.Offset <= _position.Offset;
                if (textTop is null || startsBefore)
                {
                    textTop = offset.Top + item.Rect.Top;
                }
            }
        }

        return textTop;
    }

    // The place in the document where a part of a line starts
    public static DomPosition? FindStart(BoxFragment block, LineItem item)
    {
        return (block.Node as LayoutBlock)?.InlineContent?.Map.FindPosition(item.Characters.Start, false);
    }
}
