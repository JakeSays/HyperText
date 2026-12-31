using System.Numerics;
using HyperText.Fonts.Glyphs;
using HyperText.Layout.Paths;

namespace HyperText.Painting.Display;

// Draws glyphs of one font.
internal sealed class GlyphStep : DrawingStep
{
    public GlyphBlock Glyphs { get; }

    // The place of the first glyph on the baseline
    public Vector2 Origin { get; }

    public PaintFill Fill { get; }

    public float Opacity { get; }

    // The line around the letters, or null if the letters themselves are filled.
    public StrokeStyle? Stroke { get; }

    // The standard deviation of the blur for a shadow, or zero
    public float Blur { get; }

    // Whether the glyphs are a shadow. Even colorful glyphs then only have the color of the shadow.
    public bool IsShadow { get; }

    public override DisplayList? InnerDrawing => Fill.Drawing;

    public GlyphStep(GlyphBlock glyphs, Vector2 origin, PaintFill fill, float opacity = 1, StrokeStyle? stroke = null, float blur = 0, bool isShadow = false)
        : base(AddBlur(glyphs.Bounds.Move(origin.X, origin.Y).Expand(stroke?.Extent ?? 0), blur))
    {
        IsShadow = isShadow;
        Glyphs = glyphs;
        Origin = origin;
        Fill = fill;
        Opacity = opacity;
        Stroke = stroke;
        Blur = blur;
    }
}
