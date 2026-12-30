using HyperText.Css;
using HyperText.Css.Properties;

namespace HyperText.Layout.Geometry;

// Translates between the coordinates of lines and blocks and those of the screen.
internal static class WritingDirectionExtensions
{
    extension(CssWritingDirection direction)
    {
        // Whether the top of the letters is at the end of the block. This is the case if the lines run down, and the next line is
        // on the right.
        public bool HasFlippedLines => direction.WritingMode is CssValueKeyword.VerticalLr;

        // The coordinates of a line. They start at the left end of the letters and at their top, whatever the direction of the
        // text and of the block is.
        public CssWritingDirection LineDirection => direction.HasFlippedLines
            ? new CssWritingDirection(CssValueKeyword.VerticalRl, false)
            : new CssWritingDirection(direction.WritingMode, false);

        // Whether the lines of both run along the same axis.
        public bool IsParallelTo(CssWritingDirection other)
        {
            return direction.IsHorizontal == other.IsHorizontal;
        }

        public LogicalSize ToLogical(PhysicalSize size)
        {
            return direction.IsHorizontal
                ? new LogicalSize(size.Width, size.Height)
                : new LogicalSize(size.Height, size.Width);
        }

        public PhysicalSize ToPhysical(LogicalSize size)
        {
            return direction.IsHorizontal
                ? new PhysicalSize(size.Inline, size.Block)
                : new PhysicalSize(size.Block, size.Inline);
        }

        // The position of a box in another one.
        public PhysicalOffset ToPhysical(LogicalOffset offset, PhysicalSize outerSize, PhysicalSize innerSize)
        {
            var outer = direction.ToLogical(outerSize);
            var inner = direction.ToLogical(innerSize);
            var inline = direction.HasReversedLines
                ? outer.Inline - offset.Inline - inner.Inline
                : offset.Inline;
            var block = direction.HasReversedBlocks
                ? outer.Block - offset.Block - inner.Block
                : offset.Block;
            return direction.IsHorizontal
                ? new PhysicalOffset(inline, block)
                : new PhysicalOffset(block, inline);
        }

        public LogicalOffset ToLogical(PhysicalOffset offset, PhysicalSize outerSize, PhysicalSize innerSize)
        {
            var outer = direction.ToLogical(outerSize);
            var inner = direction.ToLogical(innerSize);
            var inline = direction.IsHorizontal
                ? offset.Left
                : offset.Top;
            var block = direction.IsHorizontal
                ? offset.Top
                : offset.Left;
            if (direction.HasReversedLines)
            {
                inline = outer.Inline - inline - inner.Inline;
            }

            if (direction.HasReversedBlocks)
            {
                block = outer.Block - block - inner.Block;
            }

            return new LogicalOffset(inline, block);
        }

        public PhysicalRect ToPhysical(LogicalRect rect, PhysicalSize outerSize)
        {
            var size = direction.ToPhysical(rect.Size);
            return new PhysicalRect(direction.ToPhysical(rect.Offset, outerSize, size), size);
        }

        public LogicalRect ToLogical(PhysicalRect rect, PhysicalSize outerSize)
        {
            return new LogicalRect(direction.ToLogical(rect.Offset, outerSize, rect.Size), direction.ToLogical(rect.Size));
        }

        public BoxStrut ToLogical(PhysicalStrut strut)
        {
            var (lineStart, lineEnd) = direction.IsHorizontal
                ? (strut.Left, strut.Right)
                : (strut.Top, strut.Bottom);
            var (blockStart, blockEnd) = direction.IsHorizontal
                ? (strut.Top, strut.Bottom)
                : (strut.Left, strut.Right);
            if (direction.HasReversedLines)
            {
                (lineStart, lineEnd) = (lineEnd, lineStart);
            }

            if (direction.HasReversedBlocks)
            {
                (blockStart, blockEnd) = (blockEnd, blockStart);
            }

            return new BoxStrut(lineStart, lineEnd, blockStart, blockEnd);
        }

        public PhysicalStrut ToPhysical(BoxStrut strut)
        {
            var (lineStart, lineEnd) = direction.HasReversedLines
                ? (strut.InlineEnd, strut.InlineStart)
                : (strut.InlineStart, strut.InlineEnd);
            var (blockStart, blockEnd) = direction.HasReversedBlocks
                ? (strut.BlockEnd, strut.BlockStart)
                : (strut.BlockStart, strut.BlockEnd);
            return direction.IsHorizontal
                ? new PhysicalStrut(blockStart, lineEnd, blockEnd, lineStart)
                : new PhysicalStrut(lineStart, blockEnd, lineEnd, blockStart);
        }

        // Translates sides from this direction to that of another box.
        public LogicalSides ToLogical(LogicalSides sides, CssWritingDirection target)
        {
            if (sides is LogicalSides.None || direction == target)
            {
                return sides;
            }

            var marks = new BoxStrut(
                Mark(sides, LogicalSides.InlineStart),
                Mark(sides, LogicalSides.InlineEnd),
                Mark(sides, LogicalSides.BlockStart),
                Mark(sides, LogicalSides.BlockEnd));
            var result = target.ToLogical(direction.ToPhysical(marks));
            return ReadMark(result.InlineStart, LogicalSides.InlineStart)
                | ReadMark(result.InlineEnd, LogicalSides.InlineEnd)
                | ReadMark(result.BlockStart, LogicalSides.BlockStart)
                | ReadMark(result.BlockEnd, LogicalSides.BlockEnd);
        }
    }

    private static LayoutUnit Mark(LogicalSides sides, LogicalSides side)
    {
        return sides.HasFlag(side)
            ? LayoutUnit.FromPixels(1)
            : LayoutUnit.Zero;
    }

    private static LogicalSides ReadMark(LayoutUnit mark, LogicalSides side)
    {
        return mark.IsZero
            ? LogicalSides.None
            : side;
    }
}
