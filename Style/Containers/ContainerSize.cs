using System;
using HyperText.Css.Properties;
using HyperText.Style.Anchors;

namespace HyperText.Style.Containers;

// What the last layout found out about a container
internal readonly struct ContainerSize : IEquatable<ContainerSize>
{
    // The size of the content in pixels of the screen. A length is null if it is not known, or if
    // the container does not allow others to test it.
    public float? Width { get; }

    public float? Height { get; }

    public ContainerScrolling Scrolling { get; }

    // The position of an absolute box, or null for the first one
    public PositionFallback? Position { get; }

    // The direction of the box that the position relates to
    public CssWritingDirection PositionDirection { get; }

    public ContainerSize(
        float? width,
        float? height,
        ContainerScrolling scrolling,
        PositionFallback? position = null,
        CssWritingDirection positionDirection = default)
    {
        Width = width;
        Height = height;
        Scrolling = scrolling;
        Position = position;
        PositionDirection = positionDirection;
    }

    // The same container after the user has scrolled something
    public ContainerSize(ContainerSize other, ContainerScrolling scrolling)
        : this(other.Width, other.Height, scrolling, other.Position, other.PositionDirection)
    {
    }

    public bool Equals(ContainerSize other)
    {
        return Width == other.Width
            && Height == other.Height
            && Scrolling == other.Scrolling
            && Equals(Position, other.Position)
            && PositionDirection == other.PositionDirection;
    }

    public override bool Equals(object? obj)
    {
        return obj is ContainerSize other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Width, Height, Scrolling, Position, PositionDirection);
    }

    public static bool operator ==(ContainerSize left, ContainerSize right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(ContainerSize left, ContainerSize right)
    {
        return !left.Equals(right);
    }
}
