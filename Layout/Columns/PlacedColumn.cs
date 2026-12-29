using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;

namespace Std.Html.Layout.Columns;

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
