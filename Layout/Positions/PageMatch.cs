using HyperText.Layout.Boxes;

namespace HyperText.Layout.Positions;

// A place where the searched text occurs
internal readonly struct PageMatch
{
    public LayoutBlock Block { get; }

    // The characters in the text of the block
    public TextRange Range { get; }

    // The number of the first part of the block in the text of the page
    public int Part { get; }

    // The box of the SVG image that contains the block, or null for all other blocks
    public LayoutNode? Drawing { get; }

    public PageMatch(LayoutBlock block, TextRange range, int part, LayoutNode? drawing)
    {
        Block = block;
        Range = range;
        Part = part;
        Drawing = drawing;
    }
}
