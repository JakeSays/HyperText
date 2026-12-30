using System;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Inline;

// The widths that the lines of a block depend on. With other ones, the text breaks at other places.
internal readonly struct LineWidths : IEquatable<LineWidths>
{
    private readonly LayoutUnit _blockWidth;
    private readonly LayoutUnit _contentStart;
    private readonly LayoutUnit _availableWidth;
    private readonly LayoutUnit _percentageWidth;

    public LineWidths(LayoutUnit blockWidth, LayoutUnit contentStart, LayoutUnit availableWidth, LayoutUnit percentageWidth)
    {
        _blockWidth = blockWidth;
        _contentStart = contentStart;
        _availableWidth = availableWidth;
        _percentageWidth = percentageWidth;
    }

    public bool Equals(LineWidths other)
    {
        return _blockWidth == other._blockWidth
            && _contentStart == other._contentStart
            && _availableWidth == other._availableWidth
            && _percentageWidth == other._percentageWidth;
    }

    public override bool Equals(object? obj)
    {
        return obj is LineWidths other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(_blockWidth, _contentStart, _availableWidth, _percentageWidth);
    }
}
