using System;
using HyperText.Layout.Scrolling;

namespace HyperText.Layout.Snapping;

// The areas at which the content of a box has stopped, which can be a different one in each
// direction. Null stands for none.
internal readonly struct SnapTargets : IEquatable<SnapTargets>
{
    public ScrollTarget? Horizontal { get; }

    public ScrollTarget? Vertical { get; }

    public SnapTargets(ScrollTarget? horizontal, ScrollTarget? vertical)
    {
        Horizontal = horizontal;
        Vertical = vertical;
    }

    public ScrollTarget? Find(bool isHorizontal)
    {
        return isHorizontal
            ? Horizontal
            : Vertical;
    }

    public bool Equals(SnapTargets other)
    {
        return Nullable.Equals(Horizontal, other.Horizontal) && Nullable.Equals(Vertical, other.Vertical);
    }

    public override bool Equals(object? obj)
    {
        return obj is SnapTargets other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Horizontal, Vertical);
    }
}
