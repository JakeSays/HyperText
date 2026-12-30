using System;

namespace HyperText.Style.Containers;

// What the function "scroll-state()" can test about a container
internal readonly struct ContainerScrolling : IEquatable<ContainerScrolling>
{
    // The sides where more of the content is
    public ContainerSides ScrollableSides { get; }

    // The sides toward which the user has scrolled the last time in each direction
    public ContainerSides ScrolledSides { get; }

    // The edges that a sticky box currently stays at
    public ContainerSides StuckSides { get; }

    // Whether the content of the box around the container stops at it.
    public bool IsSnappedHorizontally { get; }

    public bool IsSnappedVertically { get; }

    public ContainerScrolling(
        ContainerSides scrollableSides,
        ContainerSides scrolledSides,
        ContainerSides stuckSides,
        bool isSnappedHorizontally,
        bool isSnappedVertically)
    {
        ScrollableSides = scrollableSides;
        ScrolledSides = scrolledSides;
        StuckSides = stuckSides;
        IsSnappedHorizontally = isSnappedHorizontally;
        IsSnappedVertically = isSnappedVertically;
    }

    public bool Equals(ContainerScrolling other)
    {
        return ScrollableSides == other.ScrollableSides
            && ScrolledSides == other.ScrolledSides
            && StuckSides == other.StuckSides
            && IsSnappedHorizontally == other.IsSnappedHorizontally
            && IsSnappedVertically == other.IsSnappedVertically;
    }

    public override bool Equals(object? obj)
    {
        return obj is ContainerScrolling other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(ScrollableSides, ScrolledSides, StuckSides, IsSnappedHorizontally, IsSnappedVertically);
    }

    public static bool operator ==(ContainerScrolling left, ContainerScrolling right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(ContainerScrolling left, ContainerScrolling right)
    {
        return !left.Equals(right);
    }
}
