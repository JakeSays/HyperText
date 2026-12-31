using System;
using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Layout.Boxes;

namespace HyperText.Layout.Scrolling;

// The part of the document that a scroll position belongs to. The boxes can be new ones in the next
// frame.
internal readonly struct ScrollTarget : IEquatable<ScrollTarget>
{
    private const int NoColumn = -1;

    private readonly Node? _source;
    private readonly CssPseudoElement? _part;
    private readonly int _columnIndex;

    public ScrollTarget(LayoutNode node)
    {
        // The content of a "fieldset" element is a box of its own.
        _source = node.Source ?? node.Parent?.Source;
        _part = node.PseudoElement;
        _columnIndex = node.ColumnIndex ?? NoColumn;
    }

    // One of the columns in a box
    public ScrollTarget(LayoutBox box, int columnIndex)
        : this(box)
    {
        _part = CssPseudoElement.Column;
        _columnIndex = columnIndex;
    }

    public bool Equals(ScrollTarget other)
    {
        return _source == other._source && _part == other._part && _columnIndex == other._columnIndex;
    }

    public override bool Equals(object? obj)
    {
        return obj is ScrollTarget other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(_source, _part, _columnIndex);
    }
}
