using HyperText.Painting.Display;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Layers;

// The areas that boxes around a layer cut off. A layer is drawn separately, so these boxes have to be known then.
internal sealed class ClipChain
{
    public ClipChain? Parent { get; }

    public RoundedRect Shape { get; }

    // The number of areas in the chain
    public int Count { get; }

    public ClipChain(ClipChain? parent, RoundedRect shape)
    {
        Parent = parent;
        Shape = shape;
        Count = (parent?.Count ?? 0) + 1;
    }

    // Adds all clippings, from the outermost to the innermost.
    public void AddTo(DisplayListBuilder list)
    {
        Parent?.AddTo(list);
        list.Clip(Shape);
    }
}
