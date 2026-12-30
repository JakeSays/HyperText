using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Columns;

// A column with its place in the element.
internal readonly struct PlacedColumn
{
    public BoxFragment Fragment { get; }

    public LogicalOffset Offset { get; }

    public PlacedColumn(BoxFragment fragment, LogicalOffset offset)
    {
        Fragment = fragment;
        Offset = offset;
    }
}
