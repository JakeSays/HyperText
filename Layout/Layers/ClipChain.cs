namespace HyperText.Layout.Layers;

// The areas that boxes around a layer cut off. A layer is drawn separately, so these boxes have to
// be known then.
internal sealed class ClipChain
{
    public ClipChain? Parent { get; }

    public BoxClip Clip { get; }

    // The number of areas in the chain
    public int Count { get; }

    public ClipChain(ClipChain? parent, BoxClip clip)
    {
        Parent = parent;
        Clip = clip;
        Count = (parent?.Count ?? 0) + 1;
    }
}
