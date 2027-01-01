using HyperText.Layout.Boxes;
using HyperText.Layout.Positions;

namespace HyperText.Ui.Common.Accessibility;

// A part of a text on the page. Together, the pieces of an element show where the element is.
internal readonly struct TextPiece
{
    public LayoutNode Node { get; }

    // The characters in the text of the block
    public TextRange Characters { get; }

    public TextPiece(LayoutNode node, TextRange characters)
    {
        Node = node;
        Characters = characters;
    }
}
