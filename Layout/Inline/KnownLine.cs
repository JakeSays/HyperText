using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;

namespace Std.Html.Layout.Inline;

// A line of text from an earlier attempt to find the height of the columns.
internal sealed class KnownLine
{
    public LineStart Start { get; }

    public LineFragment Fragment { get; }

    // The distance of the text from the edge of the formatting context, which depends on "text-align"
    public LayoutUnit LineOffset { get; }

    public KnownLine(LineStart start, LineFragment fragment, LayoutUnit lineOffset)
    {
        Start = start;
        Fragment = fragment;
        LineOffset = lineOffset;
    }
}
