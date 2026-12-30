using System;
using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Style;

namespace HyperText.Layout.Lists;

// The element, or the generated part of an element such as "::before", that changes a counter.
internal readonly struct CounterOrigin : IEquatable<CounterOrigin>
{
    public Element Element { get; }

    public CssPseudoElement? Part { get; }

    // The nearest element around this one that has a box.
    public Element? LayoutParent
    {
        get
        {
            var parent = Part is null
                ? FindParent(Element)
                : Element;
            while (parent is { RenderingData: ElementStyle { Style.Box.Display.IsContents: true } })
            {
                parent = FindParent(parent);
            }

            return parent;
        }
    }

    public CounterOrigin(Element element, CssPseudoElement? part)
    {
        Element = element;
        Part = part;
    }

    public static bool operator ==(CounterOrigin first, CounterOrigin second)
    {
        return first.Equals(second);
    }

    public static bool operator !=(CounterOrigin first, CounterOrigin second)
    {
        return !first.Equals(second);
    }

    // Whether the element is somewhere around this one.
    public bool IsInside(Element element)
    {
        var parent = Part is null
            ? FindParent(Element)
            : Element;
        while (parent is not null)
        {
            if (parent == element)
            {
                return true;
            }

            parent = FindParent(parent);
        }

        return false;
    }

    public bool Equals(CounterOrigin other)
    {
        return Element == other.Element && Part == other.Part;
    }

    public override bool Equals(object? other)
    {
        return other is CounterOrigin origin && Equals(origin);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Element, Part);
    }

    private static Element? FindParent(Element element)
    {
        return element.GetComposedParent() as Element;
    }
}
