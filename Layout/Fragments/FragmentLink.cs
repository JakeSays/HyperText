using HyperText.Layout.Geometry;

namespace HyperText.Layout.Fragments;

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
