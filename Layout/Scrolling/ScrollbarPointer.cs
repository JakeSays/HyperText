using System;
using HyperText.Style.Selectors;

namespace HyperText.Layout.Scrolling;

// The scroll bar under the mouse with the parts that the mouse points at and presses
internal sealed class ScrollbarPointer : IEquatable<ScrollbarPointer>
{
    public ScrollTarget Target { get; }

    public bool IsHorizontal { get; }

    public ScrollbarPart HoveredPart { get; }

    public ScrollbarPart PressedPart { get; }

    public ScrollbarPointer(ScrollTarget target, bool isHorizontal, ScrollbarPart hoveredPart, ScrollbarPart pressedPart)
    {
        Target = target;
        IsHorizontal = isHorizontal;
        HoveredPart = hoveredPart;
        PressedPart = pressedPart;
    }

    public bool Equals(ScrollbarPointer? other)
    {
        return other is not null
            && Target.Equals(other.Target)
            && IsHorizontal == other.IsHorizontal
            && HoveredPart == other.HoveredPart
            && PressedPart == other.PressedPart;
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as ScrollbarPointer);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Target, IsHorizontal, HoveredPart, PressedPart);
    }
}
