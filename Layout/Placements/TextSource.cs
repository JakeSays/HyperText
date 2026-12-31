using System.Numerics;
using HyperText.Layout.Positions;
using HyperText.Layout.Text;
using TextNode = HyperText.Dom.Text;

namespace HyperText.Layout.Placements;

// Everything that the public description of a text needs from the layout. None of it changes after
// the layout.
internal sealed class TextSource
{
    // The glyphs, or null if the text only has lines and marks
    public ShapedText? Shape { get; }

    // The start of the glyphs on the baseline, in the units of the layout
    public Vector2 Origin { get; }

    // From these units to those of the public places in the line
    public PlacementUnits LineUnits { get; }

    // From the public places in the line to those around the text, or null if both are the same
    public Matrix3x2? LineTransform { get; }

    // The characters of the whole block, and the range of this text in them
    public string BlockText { get; }

    public TextRange Characters { get; }

    // The origin in the document, or null for generated text
    public TextNode? Node { get; private set; }

    public int NodeStart { get; private set; }

    public int NodeEnd { get; private set; }

    public TextSource(ShapedText? shape, Vector2 origin, PlacementUnits lineUnits, Matrix3x2? lineTransform, string blockText, TextRange characters)
    {
        Shape = shape;
        Origin = origin;
        LineUnits = lineUnits;
        LineTransform = lineTransform;
        BlockText = blockText;
        Characters = characters;
    }

    // Finds the characters in the document. The map is that of the block with the text.
    public void FindNode(TextNode node, Positions.TextMap map)
    {
        if (map.FindPosition(Characters.Start, false) is not { } start || start.Node != node)
        {
            return;
        }

        Node = node;
        NodeStart = start.Offset;
        NodeEnd = map.FindPosition(Characters.End, true) is { } end && end.Node == node
            ? end.Offset
            : node.Length;
    }
}
