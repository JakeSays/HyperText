using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Layout.Inline;

namespace HyperText.Layout.Positions;

// A text node on the page, or an element that counts as a single character, such as an image.
internal readonly struct PageTextPart
{
    public Node Node { get; }

    public LayoutNode Box { get; }

    // The block with the text, or null for an image that is a block of its own.
    public InlineContent? Content { get; }

    // The place of the node in the map of the block
    public int FirstUnit { get; }

    public int UnitCount { get; }

    // The number of characters in the document
    public int Length => Node is CharacterData text
        ? text.Length
        : 1;

    // The first character of the node after this part
    public int NodeEnd => Content is null
        ? Length
        : Content.Map.Units[FirstUnit + UnitCount - 1].NodeEnd;

    public PageTextPart(Node node, LayoutNode box, InlineContent? content = null, int firstUnit = 0, int unitCount = 0)
    {
        Node = node;
        Box = box;
        Content = content;
        FirstUnit = firstUnit;
        UnitCount = unitCount;
    }

    // The characters of the block for a part of the node
    public TextRange FindRange(int nodeStart, int nodeEnd)
    {
        if (Content is null)
        {
            return default;
        }

        var map = Content.Map;
        return new TextRange(map.FindTextOffset(FirstUnit, UnitCount, nodeStart), map.FindTextOffset(FirstUnit, UnitCount, nodeEnd));
    }
}
