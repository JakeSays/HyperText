using System;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Floats;

// The place of a floating box, including its margins. Lines cannot use it.
internal sealed class ExclusionArea : IEquatable<ExclusionArea>
{
    public FlowRect Rect { get; }

    public FloatSide Side { get; }

    // Whether this is the area of a first letter with the property "initial-letter". The property
    // "clear" ignores such an area.
    public bool IsInitialLetter { get; }

    // The part of the area that lines cannot use, or null for all of it. Other boxes always stay
    // outside of the whole area.
    public ExclusionShape? Shape { get; }

    // Whether all areas before this one end above it. The exclusion space sets this.
    public bool IsPastOthers { get; set; }

    public ExclusionArea(FlowRect rect, FloatSide side, bool isInitialLetter = false, ExclusionShape? shape = null)
    {
        IsInitialLetter = isInitialLetter;
        Rect = rect;
        Side = side;
        Shape = shape;
    }

    public ExclusionArea Move(FlowOffset distance)
    {
        if (distance == default)
        {
            return this;
        }

        var start = new FlowOffset(Rect.LineStart + distance.Line, Rect.BlockStart + distance.Block);
        var end = new FlowOffset(Rect.LineEnd + distance.Line, Rect.BlockEnd + distance.Block);
        return new ExclusionArea(new FlowRect(start, end), Side, IsInitialLetter, Shape);
    }

    public bool Equals(ExclusionArea? other)
    {
        return other is not null
            && Rect == other.Rect
            && Side == other.Side
            && IsInitialLetter == other.IsInitialLetter
            && Equals(Shape, other.Shape);
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as ExclusionArea);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Rect, Side, IsInitialLetter);
    }

    public override string ToString()
    {
        return $"{Side} {Rect}";
    }
}
