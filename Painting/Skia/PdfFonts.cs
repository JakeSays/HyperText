using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using HyperText.Fonts;
using HyperText.Fonts.Glyphs;
using HyperText.Painting.Display;
using HyperText.Painting.Pages;
using SkiaSharp;

namespace HyperText.Painting.Skia;

// The fonts of a PDF file, with nothing but the glyphs of its text. SkiaSharp would put complete
// fonts into the file, and a font with Chinese characters has many megabytes.
internal sealed class PdfFonts : IDisposable
{
    private readonly Dictionary<FontFace, SKTypeface> _typefaces = [];

    // A text appears several times if it has shadows.
    private readonly Dictionary<GlyphBlock, SKTextBlob?> _blobs = [];

    private PdfFonts()
    {
    }

    public static PdfFonts Create(ImmutableArray<PrintedPage> pages)
    {
        var glyphs = new Dictionary<FontFace, HashSet<ushort>>();
        foreach (var page in pages)
        {
            AddGlyphs(page.DisplayList, glyphs);
        }

        var fonts = new PdfFonts();
        foreach (var (face, numbers) in glyphs)
        {
            if (face.CreateSubset(numbers) is { } typeface)
            {
                fonts._typefaces.Add(face, typeface);
            }
        }

        return fonts;
    }

    public void Dispose()
    {
        foreach (var blob in _blobs.Values)
        {
            blob?.Dispose();
        }

        foreach (var typeface in _typefaces.Values)
        {
            typeface.Dispose();
        }
    }

    // The glyphs in the font of the file, or null if there are none
    public SKTextBlob? FindBlob(GlyphBlock block)
    {
        if (!_typefaces.TryGetValue(block.Font.Face, out var typeface))
        {
            return block.Blob;
        }

        if (!_blobs.TryGetValue(block, out var blob))
        {
            using var font = block.Font.CreateSkiaFont(typeface);
            blob = block.CreateBlob(font);
            _blobs.Add(block, blob);
        }

        return blob;
    }

    private static void AddGlyphs(DisplayList list, Dictionary<FontFace, HashSet<ushort>> glyphs)
    {
        foreach (var step in list.Steps)
        {
            switch (step)
            {
                case GlyphStep text:
                    ref var numbers = ref CollectionsMarshal.GetValueRefOrAddDefault(glyphs, text.Glyphs.Font.Face, out _);
                    numbers ??= [];
                    numbers.UnionWith(text.Glyphs.PlainGlyphs);
                    break;
                case ImageStep { Image: DrawnImage image }:
                    AddGlyphs(image.Drawing, glyphs);
                    break;
                default:
                    // Everything else does not contain any text.
                    break;
            }
        }
    }
}
