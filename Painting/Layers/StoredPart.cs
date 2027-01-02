using System.Collections.Immutable;
using System.Numerics;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;
using HyperText.Painting.Display;

namespace HyperText.Painting.Layers;

// The drawing steps of a box in one phase, with everything that they depend on apart from the box
// itself. A change of a style or of the layout creates another box.
internal sealed class StoredPart
{
    private readonly PhysicalOffset _offset;
    private readonly PaintRect _bounds;

    // What the mouse did with a scroll bar. This only matters if the part contains scroll bars.
    private readonly ScrollbarPointer? _pointer;

    // The step for the last page, and where the box was there
    private StoredStep? _step;
    private PhysicalOffset _stepOffset;

    public DisplayList List { get; }

    // The places of the content in boxes that the user can scroll
    public ImmutableArray<StoredScroll> Scrolls { get; }

    public bool HasScrollbars { get; }

    public StoredPart(DisplayList list, PhysicalOffset offset, ImmutableArray<StoredScroll> scrolls, bool hasScrollbars, ScrollbarPointer? pointer)
    {
        List = list;
        _offset = offset;
        _bounds = DisplayListMeasurer.Measure(list);
        Scrolls = scrolls;
        HasScrollbars = hasScrollbars;
        _pointer = pointer;
    }

    // Whether the part looks the same at another place. Backgrounds and borders are on whole
    // pixels, so a distance with a fraction could move their edges.
    public bool IsValid(PhysicalOffset offset, ScrollbarPointer? pointer)
    {
        var distance = offset - _offset;
        if (!distance.Left.IsInteger || !distance.Top.IsInteger || (HasScrollbars && pointer != _pointer))
        {
            return false;
        }

        foreach (var scroll in Scrolls)
        {
            if (!scroll.IsUnchanged)
            {
                return false;
            }
        }

        return true;
    }

    // Most boxes are at the same place as on the page before.
    public StoredStep FindStep(PhysicalOffset offset)
    {
        if (_step is null || _stepOffset != offset)
        {
            var distance = offset - _offset;
            var translation = new Vector2(distance.Left.ToSingle(), distance.Top.ToSingle());
            _step = new StoredStep(List, translation, _bounds.Move(translation.X, translation.Y));
            _stepOffset = offset;
        }

        return _step;
    }
}
