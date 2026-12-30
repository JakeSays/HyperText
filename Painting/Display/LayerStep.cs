using HyperText.Painting.Filters;

namespace HyperText.Painting.Display;

// Draws the next steps to a layer of their own, which then appears as a whole.
internal sealed class LayerStep : PaintStep
{
    public float Opacity { get; }

    public PaintBlendMode BlendMode { get; }

    // Whether the brightness of the layer becomes its opacity, as in most masks.
    public bool IsLuminance { get; }

    // A calculation with the pixels of the layer, or null
    public PaintFilter? Filter { get; }

    // What the layer shows before anything is drawn to it, or null if it is empty
    public Backdrop? Backdrop { get; }

    public LayerStep(float opacity, PaintBlendMode blendMode, bool isLuminance = false, PaintFilter? filter = null, Backdrop? backdrop = null)
    {
        Backdrop = backdrop;
        Filter = filter;
        Opacity = opacity;
        BlendMode = blendMode;
        IsLuminance = isLuminance;
    }
}
