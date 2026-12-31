using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using System.Threading;
using HyperText.Fonts.Files;
using HyperText.Layout;
using SkiaSharp;

namespace HyperText.Fonts.Web;

// A font for a style sheet, which the host has delivered or which is installed. A variable font
// creates another font for each combination of its axes, because Skia cannot change them.
internal sealed class WebFontFile
{
    // The same limit as in Chrome
    public const long DefaultMaximumSize = LayoutLimits.DefaultMaximumFontSize;

    // A design with all weights in both slants has 18 of them.
    public const int DefaultMaximumVariantCount = LayoutLimits.DefaultMaximumFontVariantCount;

    // Printing uses the same files as the screen, but in another thread.
    private readonly Lock _lock = new();

    // The tables, or null if the font is installed
    private readonly FontTables? _tables;
    private readonly Dictionary<string, FontFace> _variants = new(StringComparer.Ordinal);
    private readonly int _maximumVariantCount;

    // The font with the usual value of all axes
    public FontFace Face { get; }

    public ImmutableArray<FontAxis> Axes { get; }

    // The values of the axes in the style that the system has chosen, or empty if this is not known
    // or if the font is not installed
    public ImmutableArray<float> Instance { get; } = [];

    // The colors of a colorful font, or null
    public FontPalettes? Palettes { get; }

    public bool IsInstalled => _tables is null;

    private WebFontFile(FontFace face, FontTables tables, int maximumVariantCount)
    {
        Face = face;
        _tables = tables;
        _maximumVariantCount = maximumVariantCount;
        Axes = FontAxis.ReadAll(tables);
        Palettes = FontPalettes.Read(tables.GetTable(FontTableKind.ColorPalettes));
    }

    // Describes an installed font.
    public WebFontFile(FontFace installedFont, int maximumVariantCount)
    {
        var tables = InstalledFontTables.ReadDescription(installedFont.Typeface);
        Face = installedFont;
        _maximumVariantCount = maximumVariantCount;
        Axes = FontAxis.ReadAll(tables);
        Palettes = FontPalettes.Read(tables.GetTable(FontTableKind.ColorPalettes));
        if (!Axes.IsEmpty && FontAxis.ReadInstance(tables, InstalledFontTables.FindInstance(installedFont.Typeface)) is var instance && instance.Length == Axes.Length)
        {
            Instance = instance;
        }
    }

    // The result is null if the file is damaged. The size is that of the unpacked tables.
    public static WebFontFile? Read(ReadOnlyMemory<byte> file, long maximumSize, int maximumVariantCount)
    {
        return FontUnpacker.Read(file, maximumSize) is { } tables && FontChecker.Prepare(tables) && CreateFace(tables.CreateFile()) is { } face
            ? new WebFontFile(face, tables, maximumVariantCount)
            : null;
    }

    public FontAxis? FindAxis(uint tag)
    {
        foreach (var axis in Axes)
        {
            if (axis.Tag == tag)
            {
                return axis;
            }
        }

        return null;
    }

    // The font with certain values for its axes, and with certain colors or null for the usual
    // ones.
    public FontFace GetVariant(SortedDictionary<uint, float> axes, ImmutableArray<uint>? colors)
    {
        if (axes.Count == 0 && colors is null)
        {
            return Face;
        }

        var key = CreateKey(axes, colors);
        lock (_lock)
        {
            if (!_variants.TryGetValue(key, out var face))
            {
                // Each style can need another variant, so a message could contain thousands of
                // them.
                if (_variants.Count >= _maximumVariantCount)
                {
                    return Face;
                }

                face = CreateVariant(axes, colors) ?? Face;
                _variants.Add(key, face);
            }

            return face;
        }
    }

    private static string CreateKey(SortedDictionary<uint, float> axes, ImmutableArray<uint>? colors)
    {
        const char Separator = ';';
        var key = new StringBuilder();
        foreach (var (tag, value) in axes)
        {
            key.Append(CultureInfo.InvariantCulture, $"{tag}={value:R}").Append(Separator);
        }

        foreach (var color in colors ?? [])
        {
            key.Append(CultureInfo.InvariantCulture, $"{color:X8}").Append(Separator);
        }

        return key.ToString();
    }

    private FontFace? CreateVariant(SortedDictionary<uint, float> axes, ImmutableArray<uint>? colors)
    {
        var source = Face;
        if (colors is not null)
        {
            // The colors do not depend on the axes, so they can change first.
            var tables = _tables?.Clone() ?? InstalledFontTables.ReadAll(Face.Typeface);
            tables.SetTable(FontTableKind.ColorPalettes, FontPalettes.CreateTable(colors.Value));
            if (CreateFace(tables.CreateFile()) is not { } coloredFace)
            {
                return null;
            }

            source = coloredFace;
        }

        return axes.Count == 0
            ? source
            : source.CreateVariant(axes);
    }

    private static FontFace? CreateFace(byte[] file)
    {
        using var data = SKData.CreateCopy(file);
        return SKTypeface.FromData(data) is { } typeface
            ? new FontFace(typeface)
            : null;
    }
}
