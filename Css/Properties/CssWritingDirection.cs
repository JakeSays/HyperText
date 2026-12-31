using System;

namespace HyperText.Css.Properties;

// How the lines of a block follow each other, and how the text runs in them.
internal readonly struct CssWritingDirection : IEquatable<CssWritingDirection>
{
    public CssValueKeyword WritingMode { get; }

    public bool IsRightToLeft { get; }

    public bool IsHorizontal => WritingMode is CssValueKeyword.HorizontalTb;

    // Whether the second line is on the left of the first one.
    public bool HasReversedBlocks => WritingMode is CssValueKeyword.VerticalRl or CssValueKeyword.SidewaysRl;

    // Whether the text starts at the right or at the bottom. In "sideways-lr", text from left to
    // right starts at the bottom.
    public bool HasReversedLines => IsRightToLeft != (WritingMode is CssValueKeyword.SidewaysLr);

    public CssWritingDirection(CssValueKeyword writingMode, bool isRightToLeft)
    {
        WritingMode = writingMode;
        IsRightToLeft = isRightToLeft;
    }

    // Whether the start is on the right or at the bottom, for the horizontal or for the vertical
    // direction.
    public bool IsReversed(bool isHorizontal)
    {
        return isHorizontal == IsHorizontal
            ? HasReversedLines
            : HasReversedBlocks;
    }

    // Finds the actual place of a side, direction or corner.
    public CssLogicalSide Resolve(CssLogicalSide side)
    {
        switch (side)
        {
            case CssLogicalSide.Top:
            case CssLogicalSide.Right:
            case CssLogicalSide.Bottom:
            case CssLogicalSide.Left:
            case CssLogicalSide.Horizontal:
            case CssLogicalSide.Vertical:
            case CssLogicalSide.TopLeft:
            case CssLogicalSide.TopRight:
            case CssLogicalSide.BottomRight:
            case CssLogicalSide.BottomLeft:
                return side;
            case CssLogicalSide.BlockStart:
                return FindBlockSide(false);
            case CssLogicalSide.BlockEnd:
                return FindBlockSide(true);
            case CssLogicalSide.InlineStart:
                return FindInlineSide(false);
            case CssLogicalSide.InlineEnd:
                return FindInlineSide(true);
            case CssLogicalSide.Block:
                return IsHorizontal
                    ? CssLogicalSide.Vertical
                    : CssLogicalSide.Horizontal;
            case CssLogicalSide.Inline:
                return IsHorizontal
                    ? CssLogicalSide.Horizontal
                    : CssLogicalSide.Vertical;
            case CssLogicalSide.StartStart:
                return Combine(FindBlockSide(false), FindInlineSide(false));
            case CssLogicalSide.StartEnd:
                return Combine(FindBlockSide(false), FindInlineSide(true));
            case CssLogicalSide.EndStart:
                return Combine(FindBlockSide(true), FindInlineSide(false));
            case CssLogicalSide.EndEnd:
                return Combine(FindBlockSide(true), FindInlineSide(true));
            default:
                throw new ArgumentOutOfRangeException(nameof(side), side, "The side is not defined.");
        }
    }

    public bool Equals(CssWritingDirection other)
    {
        return WritingMode == other.WritingMode && IsRightToLeft == other.IsRightToLeft;
    }

    public override bool Equals(object? obj)
    {
        return obj is CssWritingDirection other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(WritingMode, IsRightToLeft);
    }

    public static bool operator ==(CssWritingDirection left, CssWritingDirection right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(CssWritingDirection left, CssWritingDirection right)
    {
        return !left.Equals(right);
    }

    private CssLogicalSide FindBlockSide(bool isEnd)
    {
        if (IsHorizontal)
        {
            return isEnd
                ? CssLogicalSide.Bottom
                : CssLogicalSide.Top;
        }

        return isEnd != HasReversedBlocks
            ? CssLogicalSide.Right
            : CssLogicalSide.Left;
    }

    private CssLogicalSide FindInlineSide(bool isEnd)
    {
        var isFarSide = isEnd != HasReversedLines;
        if (IsHorizontal)
        {
            return isFarSide
                ? CssLogicalSide.Right
                : CssLogicalSide.Left;
        }

        return isFarSide
            ? CssLogicalSide.Bottom
            : CssLogicalSide.Top;
    }

    private static CssLogicalSide Combine(CssLogicalSide first, CssLogicalSide second)
    {
        var isTop = first is CssLogicalSide.Top || second is CssLogicalSide.Top;
        var isLeft = first is CssLogicalSide.Left || second is CssLogicalSide.Left;
        if (isTop)
        {
            return isLeft
                ? CssLogicalSide.TopLeft
                : CssLogicalSide.TopRight;
        }

        return isLeft
            ? CssLogicalSide.BottomLeft
            : CssLogicalSide.BottomRight;
    }
}
