using System;
using HyperText.Fonts.Colors;
using HyperText.Fonts.Web;
using SkiaSharp;

namespace HyperText.Fonts;

/// <summary>
/// Draws the glyphs of a color font as pictures, for example for a list of emoji. Many systems
/// cannot draw such fonts themselves, or have different emoji.
/// </summary>
public sealed class ColorFont
{
    private const int BytesPerPixel = 4;

    private readonly ColorGlyphs _glyphs;

    private ColorFont(ColorGlyphs glyphs)
    {
        _glyphs = glyphs;
    }

    /// <summary>Loads a font.</summary>
    /// <param name="file">
    /// The bytes of a TrueType, OpenType, WOFF or WOFF2 file. Its colors have to be in version 1 of
    /// the table <c>COLR</c>, as in the font Noto Color Emoji of Google Fonts.
    /// </param>
    /// <param name="maximumSize">
    /// How many bytes the font can have. The default is 128 MB. The size is that after the
    /// decompression, which can be much larger than the file.
    /// </param>
    /// <returns>The font, or null if the file is damaged, too large or lacks such colors.</returns>
    public static ColorFont? Load(ReadOnlyMemory<byte> file, long maximumSize = WebFontFile.DefaultMaximumSize)
    {
        return WebFontFile.Read(file, maximumSize, WebFontFile.DefaultMaximumVariantCount) is { Face.Typeface: var typeface }
            && FontFile.HasGradients(typeface)
            ? new ColorFont(new ColorGlyphs(typeface))
            : null;
    }

    /// <summary>
    /// Draws a glyph into a transparent square in the memory. The glyph is as wide as the square.
    /// Everything that is in the memory before is lost.
    /// </summary>
    /// <param name="text">
    /// The text of a single glyph, for example an emoji. It can consist of several characters.
    /// </param>
    /// <param name="size">The width and the height of the square in pixels.</param>
    /// <param name="pixels">
    /// The address of the first pixel. Each pixel has four bytes: blue, green, red and alpha. The
    /// colors are multiplied with alpha.
    /// </param>
    /// <param name="rowBytes">The number of bytes from one row to the next one.</param>
    /// <returns>
    /// Whether the font contains a colorful glyph for the whole text. If it does not, the memory
    /// stays as it is.
    /// </returns>
    public bool Draw(string text, int size, nint pixels, int rowBytes)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);
        ArgumentOutOfRangeException.ThrowIfLessThan(rowBytes, size * BytesPerPixel);
        if (_glyphs.FindGlyph(text) is not { } glyph)
        {
            return false;
        }

        using var surface = SKSurface.Create(new SKImageInfo(size, size, SKColorType.Bgra8888, SKAlphaType.Premul), pixels, rowBytes);
        surface.Canvas.Clear(SKColors.Transparent);
        surface.Canvas.Concat(_glyphs.CreateSquareMatrix(glyph, size));
        _glyphs.DrawShapes(surface.Canvas, glyph, SKColors.Black);
        return true;
    }
}
