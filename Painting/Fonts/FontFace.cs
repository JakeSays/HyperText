using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using HarfBuzzSharp;
using SkiaSharp;
using Std.Html.Painting.Fonts.Formulas;

namespace Std.Html.Painting.Fonts;

// A font file in one weight and style. It draws with Skia and shapes text with HarfBuzz.
internal sealed class FontFace
{
    private readonly Lazy<Face> _shapingFace;
    private readonly ConcurrentDictionary<(Script Script, string Feature), bool> _features = new();
    private readonly Lazy<bool> _hasColors;
    private readonly Lazy<bool> _hasFormulaTable;
    private readonly Lazy<VerticalFontData> _verticalData;

    public SKTypeface Typeface { get; }

    // The sizes of characters in vertical lines
    public VerticalFontData VerticalData => _verticalData.Value;

    // Whether the font contains colorful pictures.
    public bool HasColors => _hasColors.Value;

    // Whether the font has the table for formulas.
    public bool HasFormulaTable => _hasFormulaTable.Value;

    public FontFace(SKTypeface typeface)
    {
        Typeface = typeface;
        _shapingFace = new Lazy<Face>(() => TableMemory.CreateFace(typeface));
        _hasFormulaTable = new Lazy<bool>(() => FormulaTable.Exists(_shapingFace.Value));
        _hasColors = new Lazy<bool>(() => FontFile.HasColors(typeface));
        _verticalData = new Lazy<VerticalFontData>(() => new VerticalFontData(typeface));
    }

    // The fonts of the face can still exist at this time. The library only removes it together with the last one.
    ~FontFace()
    {
        if (_shapingFace.IsValueCreated)
        {
            _shapingFace.Value.Dispose();
        }
    }

    // Whether the font has other forms of letters for a feature such as "smcp" in a script.
    public bool HasFeature(Script script, string feature)
    {
        return _features.GetOrAdd((script, feature), static (key, typeface) => FontFile.HasFeature(typeface, key.Script, key.Feature), Typeface);
    }

    // Creates the font for HarfBuzz. All results are in 65,536ths of a pixel. The caller has to dispose it.
    public Font CreateShapingFont(float size)
    {
        const int PartsPerPixel = 1 << 16;
        var font = new Font(_shapingFace.Value);
        var scale = (int)(size * PartsPerPixel);
        font.SetScale(scale, scale);
        font.SetFunctionsOpenType();
        GC.KeepAlive(this);
        return font;
    }

    // The same font with nothing but these glyphs, which keep their numbers. The result is null if only the complete font can be used.
    public SKTypeface? CreateSubset(HashSet<ushort> glyphs)
    {
        if (!FontFile.AllowsSubset(Typeface))
        {
            return null;
        }

        // This needs all tables, so they should not stay in the memory for as long as the font exists.
        using var face = TableMemory.CreateFace(Typeface);
        return CreateTypeface(NativeSubsetter.CreateSubset(face, glyphs));
    }

    // The font with fixed values for its axes. The result is null if this is not possible.
    public FontFace? CreateVariant(SortedDictionary<uint, float> axes)
    {
        using var face = TableMemory.CreateFace(Typeface);
        return CreateTypeface(NativeSubsetter.CreateVariant(face, axes)) is { } typeface
            ? new FontFace(typeface)
            : null;
    }

    private static SKTypeface? CreateTypeface(byte[]? file)
    {
        if (file is null)
        {
            return null;
        }

        using var data = SKData.CreateCopy(file);
        return SKTypeface.FromData(data);
    }
}
