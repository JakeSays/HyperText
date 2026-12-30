using System;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Dom;

namespace HyperText.Style.Selectors;

// What the mouse points at or presses: an element, and the parts of a form field around the place
internal sealed class PointerTarget : IEquatable<PointerTarget>
{
    public Element Element { get; }

    // The names of the parts, from the inside to the outside
    public ImmutableArray<string> Parts { get; }

    // Whether the place is on the arrow that increases a number
    public bool IsAtIncrease { get; }

    public PointerTarget(Element element)
        : this(element, [], false)
    {
    }

    public PointerTarget(Element element, ImmutableArray<string> parts, bool isAtIncrease)
    {
        Element = element;
        Parts = parts;
        IsAtIncrease = isAtIncrease;
    }

    public bool Equals(PointerTarget? other)
    {
        return other is not null
            && Element == other.Element
            && IsAtIncrease == other.IsAtIncrease
            && Parts.SequenceEqual(other.Parts, StringComparer.Ordinal);
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as PointerTarget);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Element, Parts.Length, IsAtIncrease);
    }
}
