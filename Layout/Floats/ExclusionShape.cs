using System;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Floats;

// The shape of a floating box and its place inside of the area with the margins
internal sealed class ExclusionShape : IEquatable<ExclusionShape>
{
    private readonly FloatShape _shape;

    // From the edges of the area to those of the reference box, relative to the lines
    private readonly BoxStrut _insets;

    public ExclusionShape(FloatShape shape, BoxStrut insets)
    {
        _shape = shape;
        _insets = insets;
    }

    // The part of a line that the shape covers in the formatting context, or null if the line stays
    // free.
    public ShapeInterval? FindInterval(FlowRect area, LayoutUnit lineOffset, LayoutUnit lineHeight)
    {
        var offset = lineOffset - (area.BlockStart + _insets.BlockStart);
        if (!_shape.Overlaps(offset, lineHeight))
        {
            return null;
        }

        var usedHeight = LayoutUnit.Min(lineHeight, area.BlockSize - _insets.BlockSum);
        return _shape.FindInterval(offset, usedHeight) is { } interval
            ? new ShapeInterval(Move(interval.Left, area), Move(interval.Right, area))
            : null;
    }

    public bool Equals(ExclusionShape? other)
    {
        return other is not null && _shape == other._shape && _insets == other._insets;
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as ExclusionShape);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(_shape, _insets);
    }

    // The shape always stays inside of the area.
    private LayoutUnit Move(LayoutUnit position, FlowRect area)
    {
        var inside = LayoutUnit.Min(LayoutUnit.Max(position + _insets.InlineStart, LayoutUnit.Zero), area.InlineSize);
        return area.LineStart + inside;
    }
}
