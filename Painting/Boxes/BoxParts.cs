using System;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Painting.Backgrounds;

namespace HyperText.Painting.Boxes;

// A box can continue on another printed page. It usually looks as if the finished box had been cut there.
internal static class BoxParts
{
    public static bool IsWhole(BoxFragment box)
    {
        return box.Part is null or { IsFirst: true, Token: null };
    }

    // The size of the box as if all of its parts were on one page
    public static PhysicalSize FindWholeSize(BoxFragment box)
    {
        if (IsWhole(box) || box.Node is not LayoutBox node)
        {
            return box.Size;
        }

        var direction = box.Style.Direction;
        return direction.ToPhysical(new LogicalSize(box.GetSize(direction).Inline, node.GetTotalBlockSize(direction)));
    }

    // The place of the whole box, with the parts on other pages before and after this one
    public static PhysicalRect FindWholeRect(BoxFragment box, PhysicalOffset offset)
    {
        if (IsWhole(box))
        {
            return new PhysicalRect(offset, box.Size);
        }

        var direction = box.Style.Direction;
        var rect = new LogicalRect(new LogicalOffset(LayoutUnit.Zero, -box.Part!.PreviousBlockSize), direction.ToLogical(FindWholeSize(box)));
        return direction.ToPhysical(rect, box.Size).Move(offset);
    }

    // The area of the background. It continues that of the previous page, unless every part looks like a box of its own. The rectangle does not
    // contain the captions of a table.
    public static BackgroundArea CreateArea(BoxFragment box, PhysicalRect rect)
    {
        if (IsWhole(box))
        {
            return new BackgroundArea(rect, box.Borders, box.Padding);
        }

        var positioningRect = box.Node is LayoutTable table
            ? FindWholeTableRect(table, box, rect)
            : FindWholeRect(box, rect.Offset);
        if (box.Style.Border.BoxDecorationBreak is not CssValueKeyword.Slice)
        {
            positioningRect.Offset = rect.Offset;
        }

        return new BackgroundArea(rect, positioningRect, box.Borders, box.Padding, FindSides(box), BackgroundAreaKind.Part);
    }

    // The place of the border of a table, as if all of its parts were on one page. The captions are outside of it. The rectangle is that of the
    // part on this page.
    private static PhysicalRect FindWholeTableRect(LayoutTable table, BoxFragment box, PhysicalRect rect)
    {
        var direction = table.Style.Direction;
        var blockOffset = LayoutUnit.Zero;
        var ownOffset = LayoutUnit.Zero;
        LogicalRect? wholeRect = null;
        foreach (var part in table.GetParts())
        {
            if (part.Box.Table is { } parts)
            {
                var gridRect = parts.GridRect;
                gridRect.Offset += new LogicalOffset(LayoutUnit.Zero, blockOffset);
                if (part.Box == box)
                {
                    ownOffset = gridRect.Offset.Block;
                }

                // Perhaps only a caption is on this page.
                if (!gridRect.Size.Block.IsZero)
                {
                    wholeRect = wholeRect?.Unite(gridRect) ?? gridRect;
                }
            }

            blockOffset += part.Box.GetSize(direction).Block;
        }

        if (wholeRect is not { } result)
        {
            return rect;
        }

        result.Offset = new LogicalOffset(LayoutUnit.Zero, result.Offset.Block - ownOffset);
        return direction.ToPhysical(result, rect.Size).Move(rect.Offset);
    }

    // The edges that the box has on this page
    public static BoxSides FindSides(BoxFragment box)
    {
        var sides = BoxSides.All;
        if (box.Part is not { } part)
        {
            return sides;
        }

        var direction = box.Style.Direction;
        if (!part.HasStartEdge)
        {
            sides &= ~ToBoxSides(direction.Resolve(CssLogicalSide.BlockStart));
        }

        if (!part.HasEndEdge)
        {
            sides &= ~ToBoxSides(direction.Resolve(CssLogicalSide.BlockEnd));
        }

        return sides;
    }

    private static BoxSides ToBoxSides(CssLogicalSide side)
    {
        return side switch
        {
            CssLogicalSide.Top => BoxSides.Top,
            CssLogicalSide.Right => BoxSides.Right,
            CssLogicalSide.Bottom => BoxSides.Bottom,
            CssLogicalSide.Left => BoxSides.Left,
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The side is not one of the paper."),
        };
    }
}
