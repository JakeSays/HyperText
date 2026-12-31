using System;
using HyperText.Css;

namespace HyperText.Painting.Display;

internal static class BlendModes
{
    public static PaintBlendMode Create(CssValueKeyword keyword)
    {
        return keyword switch
        {
            CssValueKeyword.Normal => PaintBlendMode.Normal,
            CssValueKeyword.Multiply => PaintBlendMode.Multiply,
            CssValueKeyword.Screen => PaintBlendMode.Screen,
            CssValueKeyword.Overlay => PaintBlendMode.Overlay,
            CssValueKeyword.Darken => PaintBlendMode.Darken,
            CssValueKeyword.Lighten => PaintBlendMode.Lighten,
            CssValueKeyword.ColorDodge => PaintBlendMode.ColorDodge,
            CssValueKeyword.ColorBurn => PaintBlendMode.ColorBurn,
            CssValueKeyword.HardLight => PaintBlendMode.HardLight,
            CssValueKeyword.SoftLight => PaintBlendMode.SoftLight,
            CssValueKeyword.Difference => PaintBlendMode.Difference,
            CssValueKeyword.Exclusion => PaintBlendMode.Exclusion,
            CssValueKeyword.Hue => PaintBlendMode.Hue,
            CssValueKeyword.Saturation => PaintBlendMode.Saturation,
            CssValueKeyword.Color => PaintBlendMode.Color,
            CssValueKeyword.Luminosity => PaintBlendMode.Luminosity,
            CssValueKeyword.PlusLighter => PaintBlendMode.Add,
            _ => throw new ArgumentOutOfRangeException(nameof(keyword), keyword, "The word is not a blend mode."),
        };
    }

    // The operation between two layers of a mask. The old property has more of them, with other
    // names.
    public static PaintBlendMode CreateComposite(CssValueKeyword keyword)
    {
        return keyword switch
        {
            CssValueKeyword.Add or CssValueKeyword.SourceOver => PaintBlendMode.Normal,
            CssValueKeyword.Subtract or CssValueKeyword.SourceOut => PaintBlendMode.SourceOut,
            CssValueKeyword.Intersect or CssValueKeyword.SourceIn => PaintBlendMode.SourceIn,
            CssValueKeyword.Exclude or CssValueKeyword.Xor => PaintBlendMode.ExclusiveOr,
            CssValueKeyword.Clear => PaintBlendMode.Clear,
            CssValueKeyword.Copy => PaintBlendMode.Copy,
            CssValueKeyword.SourceAtop => PaintBlendMode.SourceAtop,
            CssValueKeyword.DestinationOver => PaintBlendMode.DestinationOver,
            CssValueKeyword.DestinationIn => PaintBlendMode.Mask,
            CssValueKeyword.DestinationOut => PaintBlendMode.DestinationOut,
            CssValueKeyword.DestinationAtop => PaintBlendMode.DestinationAtop,
            CssValueKeyword.PlusLighter => PaintBlendMode.Add,
            _ => throw new ArgumentOutOfRangeException(nameof(keyword), keyword, "The word is not an operation between layers."),
        };
    }

    // Whether the layer also changes places where it is transparent, so that even an empty one has
    // an effect.
    public static bool ChangesEmptyPlaces(PaintBlendMode mode)
    {
        return mode is PaintBlendMode.Mask
            or PaintBlendMode.SourceIn
            or PaintBlendMode.SourceOut
            or PaintBlendMode.DestinationAtop
            or PaintBlendMode.Clear
            or PaintBlendMode.Copy;
    }
}
