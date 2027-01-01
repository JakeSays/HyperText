using System;
using HyperText.Ui.Common.Geometry;

namespace HyperText.Ui.Common.Html;

// A thin line around an area on top of the page, for example around a selected picture. If the area
// does not have a width, this is a single line.
internal readonly struct PageOutline : IEquatable<PageOutline>
{
    // In the units of the toolkit
    public ViewRect Area { get; }

    // Whether the area is white inside, so that the user can find it on every picture.
    public bool IsFilled { get; }

    public PageOutline(ViewRect area, bool isFilled = false)
    {
        Area = area;
        IsFilled = isFilled;
    }

    public static bool operator ==(PageOutline left, PageOutline right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(PageOutline left, PageOutline right)
    {
        return !left.Equals(right);
    }

    public bool Equals(PageOutline other)
    {
        return Area == other.Area && IsFilled == other.IsFilled;
    }

    public override bool Equals(object? obj)
    {
        return obj is PageOutline other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Area, IsFilled);
    }
}
