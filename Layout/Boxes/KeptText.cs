using HyperText.Dom;

namespace HyperText.Layout.Boxes;

// The part of the last tree that belongs to a text of the document. It stays the same object even if its characters change, because the
// lines before and after the change still refer to it.
internal sealed class KeptText : NodeRenderingData
{
    public LayoutText Node { get; }

    public KeptText(LayoutText node)
    {
        Node = node;
    }
}
