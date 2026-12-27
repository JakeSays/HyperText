using System;
using System.Runtime.InteropServices;
using HarfBuzzSharp;
using SkiaSharp;

namespace Std.Html.Painting.Fonts;

// A font file in one weight and style. It draws with Skia and shapes text with HarfBuzz.
internal sealed class FontFace
{
    private readonly Lazy<Face> _shapingFace;
    private readonly Lazy<bool> _hasSmallCapitals;
    private readonly Lazy<bool> _hasColors;

    public SKTypeface Typeface { get; }

    // Whether the font has small capital letters of its own. For all others, the usual capital letters become smaller.
    public bool HasSmallCapitals => _hasSmallCapitals.Value;

    // Whether the font contains colorful pictures.
    public bool HasColors => _hasColors.Value;

    public FontFace(SKTypeface typeface)
    {
        Typeface = typeface;
        _shapingFace = new Lazy<Face>(CreateShapingFace);
        _hasSmallCapitals = new Lazy<bool>(() => FontFile.HasFeature(typeface, "smcp"));
        _hasColors = new Lazy<bool>(() => FontFile.HasColors(typeface));
    }

    // Creates the font for HarfBuzz. All results are in 65,536ths of a pixel.
    public Font CreateShapingFont(float size)
    {
        const int PartsPerPixel = 1 << 16;
        var font = new Font(_shapingFace.Value);
        var scale = (int)(size * PartsPerPixel);
        font.SetScale(scale, scale);
        font.SetFunctionsOpenType();
        return font;
    }

    private Face CreateShapingFace()
    {
        return new Face(ReadTable);
    }

    // HarfBuzz only asks for the tables that it needs, so large fonts do not have to be in memory completely.
    private Blob ReadTable(Face face, Tag tag)
    {
        var size = Typeface.GetTableSize(tag);
        if (size == 0)
        {
            return Blob.Empty;
        }

        var data = Marshal.AllocHGlobal(size);
        if (!Typeface.TryGetTableData(tag, 0, size, data))
        {
            Marshal.FreeHGlobal(data);
            return Blob.Empty;
        }

        return new Blob(data, size, MemoryMode.ReadOnly, () => Marshal.FreeHGlobal(data));
    }
}
