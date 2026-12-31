using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using HarfBuzzSharp;
using HyperText.Fonts.Colors;
using HyperText.Fonts.Files;
using HyperText.Fonts.Formulas;
using HyperText.Layout.Text;
using SkiaSharp;

namespace HyperText.Fonts;

// A font file in one weight and style. It draws with Skia and shapes text with HarfBuzz.
internal sealed class FontFace
{
    private readonly Lazy<Face> _shapingFace;
    private readonly ConcurrentDictionary<(Script Script, string Feature), bool> _features = new();
    private readonly ConcurrentDictionary<(bool IsBold, bool IsItalic), GlyphFont> _glyphFonts = new();
    private readonly Lazy<ColorGlyphs?> _colorGlyphs;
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

    // The glyphs whose colors Skia cannot draw on this system, or null if it can draw everything in
    // the font.
    public ColorGlyphs? ColorGlyphs => _colorGlyphs.Value;

    public FontFace(SKTypeface typeface)
        : this(typeface, ColorGlyphs.AreNecessary)
    {
    }

    // The second parameter is true if Skia needs help with the newer format for colorful glyphs.
    public FontFace(SKTypeface typeface, bool needsColorGlyphs)
    {
        Typeface = typeface;
        _shapingFace = new Lazy<Face>(() => TableMemory.CreateFace(typeface));
        _colorGlyphs = new Lazy<ColorGlyphs?>(() => needsColorGlyphs && FontFile.HasGradients(typeface)
            ? new ColorGlyphs(typeface)
            : null);
        _hasFormulaTable = new Lazy<bool>(() => FormulaTable.Exists(_shapingFace.Value));
        _hasColors = new Lazy<bool>(() => FontFile.HasColors(typeface));
        _verticalData = new Lazy<VerticalFontData>(() => new VerticalFontData(typeface));
    }

    // The fonts of the face can still exist at this time. The library only removes it together with
    // the last one.
    ~FontFace()
    {
        if (_shapingFace.IsValueCreated)
        {
            _shapingFace.Value.Dispose();
        }
    }

    // The number of the font in the file from the method below. A file with fixed values for the
    // axes only contains one font.
    public int FaceIndex
    {
        get
        {
            // The upper half is the number of a style that the font defines.
            const int IndexMask = 0xFFFF;
            if (!FindAxes().IsEmpty)
            {
                return 0;
            }

            using var stream = Typeface.OpenStream(out var index);
            return index & IndexMask;
        }
    }

    // The complete file. If the font is variable, the result contains the current values of its
    // axes.
    public byte[] ReadFile()
    {
        var axes = FindAxes();
        if (!axes.IsEmpty)
        {
            var values = new SortedDictionary<uint, float>();
            var instance = FontAxis.ReadInstance(InstalledFontTables.ReadDescription(Typeface), InstalledFontTables.FindInstance(Typeface));
            for (var i = 0; i < instance.Length && i < axes.Length; i++)
            {
                values[axes[i].Tag] = instance[i];
            }

            using var face = TableMemory.CreateFace(Typeface);
            if (NativeSubsetter.CreateVariant(face, values) is { } variant)
            {
                return variant;
            }
        }

        using var stream = Typeface.OpenStream(out _);
        var file = new byte[stream.Length];
        stream.Read(file, file.Length);
        return file;
    }

    // The same object for the same arguments
    public GlyphFont GetGlyphFont(bool isBoldSynthetic, bool isItalicSynthetic)
    {
        return _glyphFonts.GetOrAdd((isBoldSynthetic, isItalicSynthetic), key => new SkiaGlyphFont(this, key.IsBold, key.IsItalic));
    }

    // Whether the font has other forms of letters for a feature such as "smcp" in a script.
    public bool HasFeature(Script script, string feature)
    {
        return _features.GetOrAdd((script, feature), static (key, typeface) => FontFile.HasFeature(typeface, key.Script, key.Feature), Typeface);
    }

    // Finds the boxes around the visible parts of glyphs, relative to their places on the baseline.
    // The font has to be one with this file.
    public SKRect[] FindBoxes(SKFont font, ReadOnlySpan<ushort> glyphs)
    {
        var boxes = new SKRect[glyphs.Length];
        font.GetGlyphWidths(glyphs, [], boxes, null);
        if (ColorGlyphs is not { } colors)
        {
            return boxes;
        }

        var matrix = colors.CreateMatrix(font);
        for (var i = 0; i < boxes.Length; i++)
        {
            if (colors.Contains(glyphs[i]))
            {
                // Skia also rounds the boxes of colorful glyphs to whole pixels.
                boxes[i] = SKRectI.Ceiling(matrix.MapRect(colors.FindBox(glyphs[i])), true);
            }
        }

        return boxes;
    }

    // Creates the font for HarfBuzz. All results are in 65,536ths of a pixel. The caller has to
    // dispose it.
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

    // The same font with nothing but these glyphs, which keep their numbers. The result is null if
    // only the complete font can be used.
    public SKTypeface? CreateSubset(HashSet<ushort> glyphs)
    {
        if (!FontFile.AllowsSubset(Typeface))
        {
            return null;
        }

        // This needs all tables, so they should not stay in the memory for as long as the font
        // exists.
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

    private ImmutableArray<FontAxis> FindAxes()
    {
        return FontAxis.ReadAll(InstalledFontTables.ReadDescription(Typeface));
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
