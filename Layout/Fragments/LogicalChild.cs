using Std.Html.Layout.Geometry;

namespace Std.Html.Layout.Fragments;

// The content of a box while the size of the box is not known yet.
internal struct LogicalChild
{
    public Fragment Fragment { get; }

    public LogicalOffset Offset { get; set; }

    public LogicalChild(Fragment fragment, LogicalOffset offset)
    {
        Fragment = fragment;
        Offset = offset;
    }
}
