using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Painting.Layers;

// How far the user had scrolled a box when its content was drawn.
internal readonly struct StoredScroll
{
    private readonly BoxFragment _box;
    private readonly PhysicalOffset _position;

    public bool IsUnchanged => _box.Scroll?.Position == _position;

    public StoredScroll(BoxFragment box)
    {
        _box = box;
        _position = box.Scroll!.Position;
    }
}
