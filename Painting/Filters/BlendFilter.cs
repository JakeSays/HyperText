using HyperText.Painting.Display;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Filters;

// Draws the first input on top of the second one.
internal sealed class BlendFilter : PaintFilter
{
    public PaintBlendMode Mode { get; }

    public BlendFilter(PaintFilter? foreground, PaintFilter? background, PaintBlendMode mode, PaintRect? area)
        : base([foreground, background], area, isLimitedToLayer: IsLimitedToLayer(foreground, mode))
    {
        Mode = mode;
    }

    private static bool IsLimitedToLayer(PaintFilter? foreground, PaintBlendMode mode)
    {
        return mode is PaintBlendMode.SourceIn && foreground is not { HasOwnContent: true };
    }
}
