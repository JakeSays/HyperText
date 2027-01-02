using System.Collections.Generic;
using HyperText.Layout.Geometry;
using HyperText.Painting.Display;

namespace HyperText.Painting.Recoloring;

// The dark version of a list that several pages contain. It stays valid as long as the same color
// is behind the list.
internal sealed class RecoloredList
{
    // The step for the last page, and the light one that it was created from
    private StoredStep? _step;
    private StoredStep? _original;

    // What has created the list. Another one can have other colors.
    public PageRecolorer Recolorer { get; }

    // What is behind the list
    public Backdrop Backdrop { get; }

    // The area with all points where the color behind the list had an influence, or null if there
    // are none
    public PaintRect? DependentArea { get; }

    public DisplayList List { get; }

    // The areas that the list fills, at their original places
    public List<BackdropArea> Areas { get; }

    public RecoloredList(PageRecolorer recolorer, Backdrop backdrop, PaintRect? dependentArea, DisplayList list, List<BackdropArea> areas)
    {
        Recolorer = recolorer;
        Backdrop = backdrop;
        DependentArea = dependentArea;
        List = list;
        Areas = areas;
    }

    // The step that replaces a light one
    public StoredStep FindStep(StoredStep original)
    {
        if (_step is null || _original != original)
        {
            _step = new StoredStep(List, original.Translation, original.Bounds);
            _original = original;
        }

        return _step;
    }
}
