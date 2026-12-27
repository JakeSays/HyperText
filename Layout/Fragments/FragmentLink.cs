using Std.Html.Layout.Geometry;

namespace Std.Html.Layout.Fragments;

// The content of a box with its position in it.
internal readonly struct FragmentLink
{
    public BoxFragment Fragment { get; }

    public PhysicalOffset Offset { get; }

    public FragmentLink(BoxFragment fragment, PhysicalOffset offset)
    {
        Fragment = fragment;
        Offset = offset;
    }
}
