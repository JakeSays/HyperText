using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Absolute;

// A fragment, and its place in the content of a page or column
internal readonly struct BoxPlace
{
    public BoxFragment Fragment { get; }

    // The number of the page or column
    public int Page { get; }

    public PhysicalOffset Offset { get; }

    // How far "position: relative" moved the fragment and its ancestors. This is a part of the
    // offset, but does not matter for the page that something is on.
    public PhysicalOffset RelativeOffset { get; }

    // The place in the usual flow, before that move
    public PhysicalOffset FlowOffset => Offset - RelativeOffset;

    public BoxPlace(BoxFragment fragment, int page, PhysicalOffset offset, PhysicalOffset relativeOffset)
    {
        Fragment = fragment;
        Page = page;
        Offset = offset;
        RelativeOffset = relativeOffset;
    }
}
