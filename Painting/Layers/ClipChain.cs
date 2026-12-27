using Std.Html.Painting.Display;
using Std.Html.Painting.Geometry;

namespace Std.Html.Painting.Layers;

// The areas that boxes around a layer cut off. A layer is drawn separately, so these boxes have to be known then.
internal sealed class ClipChain
{
    public ClipChain? Parent { get; }

    public RoundedRect Shape { get; }

    public ClipChain(ClipChain? parent, RoundedRect shape)
    {
        Parent = parent;
        Shape = shape;
    }

    // Adds all clippings, from the outermost to the innermost.
    public void AddTo(DisplayListBuilder list)
    {
        Parent?.AddTo(list);
        list.Clip(Shape);
    }
}
