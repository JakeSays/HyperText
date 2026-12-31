using System.Collections.Generic;
using HyperText.Layout.Floats;

namespace HyperText.Layout.Inline;

// The floating boxes at the start of a line, before any text. They get their place before the line
// does.
internal sealed class LeadingFloats
{
    public static readonly LeadingFloats None = new();

    public List<PlacedFloat> Floats { get; } = [];

    // The last item with such a box
    public int LastItem { get; set; }

    // The first item after the boxes
    public int EndItem { get; set; }
}
