using System;
using System.Globalization;
using HyperText.Css.Selectors;
using HyperText.Dom;

namespace HyperText.Style;

// An element with a style, or a part of it such as "::before"
internal readonly struct StyleTarget : IEquatable<StyleTarget>
{
    public Element Element { get; }

    // The part, or null for the element itself
    public CssPseudoElement? PseudoElement { get; }

    // The name of the part, which distinguishes the parts of form fields. For the scroll mark of a
    // column, it is the number of the column.
    public string Name { get; }

    // The part around this one, for example in "::before::marker", or null
    public CssPseudoElement? Owner { get; }

    // The number of the column that a scroll mark belongs to, or null for everything else
    public int? ColumnIndex => Owner is CssPseudoElement.Column
        ? int.Parse(Name, CultureInfo.InvariantCulture)
        : null;

    public StyleTarget(Element element, CssPseudoElement? pseudoElement = null, string name = "", CssPseudoElement? owner = null)
    {
        Element = element;
        PseudoElement = pseudoElement;
        Name = name;
        Owner = owner;
    }

    public bool Equals(StyleTarget other)
    {
        return Element == other.Element && PseudoElement == other.PseudoElement && Name == other.Name && Owner == other.Owner;
    }

    public override bool Equals(object? obj)
    {
        return obj is StyleTarget other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Element, PseudoElement, Name, Owner);
    }

    public static bool operator ==(StyleTarget left, StyleTarget right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(StyleTarget left, StyleTarget right)
    {
        return !left.Equals(right);
    }
}
