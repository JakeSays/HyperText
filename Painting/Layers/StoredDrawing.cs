using System;
using HyperText.Layout.Layers;

namespace HyperText.Painting.Layers;

// The drawing steps of a box that did not change since an earlier page, for each phase.
internal sealed class StoredDrawing
{
    private readonly StoredPart?[] _parts = new StoredPart?[Enum.GetValues<PaintPhase>().Length];

    public StoredPart? this[PaintPhase phase]
    {
        get => _parts[(int)phase];
        set => _parts[(int)phase] = value;
    }
}
