using System;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;

namespace HyperText.Layout.Snapping;

// An element with the property "scroll-snap-align", at which the content of a box can stop.
internal sealed class SnapArea : IEquatable<SnapArea>
{
    private readonly PhysicalRect _rect;
    private readonly SnapAlignment _horizontalAlignment;
    private readonly SnapAlignment _verticalAlignment;

    public ScrollTarget Target { get; }

    // Whether the user cannot skip the area, because of "scroll-snap-stop: always".
    public bool AlwaysStops { get; }

    // Whether the element with the focus is in the area.
    public bool HasFocus { get; }

    // The closest area around this one in the same box, or null
    public SnapArea? Parent { get; }

    public bool HasBothAlignments => _horizontalAlignment is not SnapAlignment.None && _verticalAlignment is not SnapAlignment.None;

    // The rectangle contains the "scroll-margin". It starts at the corner of the box that scrolls,
    // before any scrolling.
    public SnapArea(
        ScrollTarget target,
        PhysicalRect rect,
        SnapAlignment horizontalAlignment,
        SnapAlignment verticalAlignment,
        bool alwaysStops,
        bool hasFocus,
        SnapArea? parent)
    {
        Target = target;
        _rect = rect;
        _horizontalAlignment = horizontalAlignment;
        _verticalAlignment = verticalAlignment;
        AlwaysStops = alwaysStops;
        HasFocus = hasFocus;
        Parent = parent;
    }

    public SnapAlignment FindAlignment(bool isHorizontal)
    {
        return isHorizontal
            ? _horizontalAlignment
            : _verticalAlignment;
    }

    public SnapRange FindRange(bool isHorizontal)
    {
        return SnapRange.Create(_rect, isHorizontal);
    }

    public bool IsIn(SnapArea other)
    {
        for (var area = Parent; area is not null; area = area.Parent)
        {
            if (area == other)
            {
                return true;
            }
        }

        return false;
    }

    // The area around this one does not count, because it is in the same list.
    public bool Equals(SnapArea? other)
    {
        return other is not null
            && Target.Equals(other.Target)
            && _rect == other._rect
            && _horizontalAlignment == other._horizontalAlignment
            && _verticalAlignment == other._verticalAlignment
            && AlwaysStops == other.AlwaysStops
            && HasFocus == other.HasFocus;
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as SnapArea);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Target, _rect);
    }
}
