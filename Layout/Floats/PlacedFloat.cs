using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;

namespace Std.Html.Layout.Floats;

// A floating box with its place.
internal readonly struct PlacedFloat
{
    public LayoutResult Result { get; }

    // The position of the box in the formatting context, without its margins
    public FlowOffset Offset { get; }

    public PlacedFloat(LayoutResult result, FlowOffset offset)
    {
        Result = result;
        Offset = offset;
    }
}
