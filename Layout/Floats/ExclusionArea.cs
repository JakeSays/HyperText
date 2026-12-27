using System;
using Std.Html.Layout.Geometry;

namespace Std.Html.Layout.Floats;

// The place of a floating box, including its margins. Lines cannot use it.
internal sealed class ExclusionArea : IEquatable<ExclusionArea>
{
    public FlowRect Rect { get; }

    public FloatSide Side { get; }

    // Whether all areas before this one end above it. The exclusion space sets this.
    public bool IsPastOthers { get; set; }

    public ExclusionArea(FlowRect rect, FloatSide side)
    {
        Rect = rect;
        Side = side;
    }

    public ExclusionArea Move(FlowOffset distance)
    {
        if (distance == default)
        {
            return this;
        }

        var start = new FlowOffset(Rect.LineStart + distance.Line, Rect.BlockStart + distance.Block);
        var end = new FlowOffset(Rect.LineEnd + distance.Line, Rect.BlockEnd + distance.Block);
        return new ExclusionArea(new FlowRect(start, end), Side);
    }

    public bool Equals(ExclusionArea? other)
    {
        return other is not null && Rect == other.Rect && Side == other.Side;
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as ExclusionArea);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Rect, Side);
    }

    public override string ToString()
    {
        return $"{Side} {Rect}";
    }
}
