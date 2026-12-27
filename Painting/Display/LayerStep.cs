using Std.Html.Painting.Filters;

namespace Std.Html.Painting.Display;

// Draws the next steps to a layer of their own, which then appears as a whole.
internal sealed class LayerStep : PaintStep
{
    public float Opacity { get; }

    public PaintBlendMode BlendMode { get; }

    // Whether the brightness of the layer becomes its opacity, which is how most masks work.
    public bool IsLuminance { get; }

    // A calculation with the pixels of the layer, or null
    public PaintFilter? Filter { get; }

    public LayerStep(float opacity, PaintBlendMode blendMode, bool isLuminance = false, PaintFilter? filter = null)
    {
        Filter = filter;
        Opacity = opacity;
        BlendMode = blendMode;
        IsLuminance = isLuminance;
    }
}
