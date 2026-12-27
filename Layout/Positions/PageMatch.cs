using Std.Html.Layout.Boxes;

namespace Std.Html.Layout.Positions;

// A place where the searched text occurs
internal readonly struct PageMatch
{
    public LayoutBlock Block { get; }

    // The characters in the text of the block
    public TextRange Range { get; }

    // The number of the first part of the block in the text of the page
    public int Part { get; }

    public PageMatch(LayoutBlock block, TextRange range, int part)
    {
        Block = block;
        Range = range;
        Part = part;
    }
}
