using System;
using SkiaSharp;

namespace HyperText.Fonts;

// How letters appear on the screen. The defaults are those of Chrome on each platform.
internal sealed class FontRendering : IEquatable<FontRendering>
{
    public static readonly FontRendering Default = CreateDefault();

    public SKFontHinting Hinting { get; }

    // Whether the three colors of a pixel on a flat screen make the edges of letters finer.
    public bool UsesColoredEdges { get; }

    // Whether the sizes of letters do not depend on the grid of pixels at all.
    public bool HasExactPositions { get; }

    // Whether the widths of all letters grow evenly with their size. Some fonts of Windows have
    // small pictures of their letters, whose widths are whole pixels.
    public bool HasLinearWidths => HasExactPositions && !OperatingSystem.IsWindows();

    // The settings for a screen with the usual density
    public FontRendering Unadapted { get; }

    public FontRendering(SKFontHinting hinting, bool usesColoredEdges, bool hasExactPositions, FontRendering? unadapted = null)
    {
        Hinting = hinting;
        UsesColoredEdges = usesColoredEdges;
        HasExactPositions = hasExactPositions;
        Unadapted = unadapted ?? this;
    }

    // On a screen with a higher density, the exact position of a letter matters more than its
    // adaptation to the pixels.
    public FontRendering Adapt(float scaling)
    {
        return scaling > 1 && !HasExactPositions
            ? new FontRendering(SKFontHinting.None, UsesColoredEdges, true, this)
            : this;
    }

    // For the value "geometricPrecision" of the property "text-rendering". Chrome only changes the
    // letters on Linux.
    public FontRendering WithExactPositions()
    {
        return HasExactPositions || !OperatingSystem.IsLinux()
            ? this
            : new FontRendering(SKFontHinting.None, UsesColoredEdges, true);
    }

    public bool Equals(FontRendering? other)
    {
        return other is not null
            && Hinting == other.Hinting
            && UsesColoredEdges == other.UsesColoredEdges
            && HasExactPositions == other.HasExactPositions;
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as FontRendering);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Hinting, UsesColoredEdges, HasExactPositions);
    }

    private static FontRendering CreateDefault()
    {
        if (OperatingSystem.IsMacOS())
        {
            return new FontRendering(SKFontHinting.None, false, true);
        }

        return OperatingSystem.IsWindows()
            ? new FontRendering(SKFontHinting.Normal, true, true)
            : new FontRendering(SKFontHinting.Slight, true, false);
    }
}
