using System.Collections.Immutable;
using HarfBuzzSharp;

namespace HyperText.Painting.Fonts;

// How the text of a style differs from the font file
internal sealed class FontAdjustment
{
    // The file lacks bold or slanted letters, so the painter creates them.
    public bool IsBoldSynthetic { get; }

    public bool IsSlantSynthetic { get; }

    // The remaining settings are those of a font from a style sheet.
    public float SizeFactor { get; }

    // The height above and below the baseline, and the additional distance between lines, relative to the size. If they are null, those of
    // the file apply.
    public float? Ascent { get; }

    public float? Descent { get; }

    public float? LineGap { get; }

    // The characters that the font is for, or null for everything in the file
    public CharacterSet? Characters { get; }

    // Features that the font always uses, unless the style contains other values for them
    public ImmutableArray<Feature> Features { get; }

    public FontAdjustment(
        bool isBoldSynthetic,
        bool isSlantSynthetic,
        float sizeFactor = 1,
        float? ascent = null,
        float? descent = null,
        float? lineGap = null,
        CharacterSet? characters = null,
        ImmutableArray<Feature>? features = null)
    {
        IsBoldSynthetic = isBoldSynthetic;
        IsSlantSynthetic = isSlantSynthetic;
        SizeFactor = sizeFactor;
        Ascent = ascent;
        Descent = descent;
        LineGap = lineGap;
        Characters = characters;
        Features = features ?? [];
    }
}
