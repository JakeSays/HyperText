using System;
using System.Buffers.Binary;
using System.Collections.Immutable;
using HyperText.Fonts.Web;
using SkiaSharp;

namespace HyperText.Fonts;

// A font from a file that the application has added to its collection
internal sealed class AddedFont
{
    // The names of the axes for the weight, the width and the slant
    private const uint WeightTag = 0x77676874;
    private const uint WidthTag = 0x77647468;
    private const uint SlantTag = 0x736C6E74;
    private const uint ItalicTag = 0x6974616C;

    private readonly WebFontFile _file;

    public string Family => _file.Face.Typeface.FamilyName;

    public int Weight => _file.Face.Typeface.FontWeight;

    // The styles that the file contains
    public FontCapabilities Capabilities { get; }

    private AddedFont(WebFontFile file)
    {
        _file = file;
        var typeface = file.Face.Typeface;
        Capabilities = new FontCapabilities(
            FindRange(WeightTag, typeface.FontWeight),
            FindRange(WidthTag, FindWidth((SKFontStyleWidth)typeface.FontWidth)),
            FindSlantRange(typeface.IsItalic));
    }

    // The result is empty if the file is damaged.
    public static ImmutableArray<AddedFont> Read(ReadOnlyMemory<byte> file)
    {
        if (file.Span.StartsWith("ttcf"u8))
        {
            return ReadCollection(file.Span);
        }

        return WebFontFile.Read(file, WebFontFile.DefaultMaximumSize, WebFontFile.DefaultMaximumVariantCount) is { } font
            ? [new AddedFont(font)]
            : [];
    }

    // The width in percent of the normal one
    public static float FindWidth(SKFontStyleWidth width)
    {
        return width switch
        {
            SKFontStyleWidth.UltraCondensed => 50,
            SKFontStyleWidth.ExtraCondensed => 62.5f,
            SKFontStyleWidth.Condensed => 75,
            SKFontStyleWidth.SemiCondensed => 87.5f,
            SKFontStyleWidth.Normal => 100,
            SKFontStyleWidth.SemiExpanded => 112.5f,
            SKFontStyleWidth.Expanded => 125,
            SKFontStyleWidth.ExtraExpanded => 150,
            SKFontStyleWidth.UltraExpanded => 200,

            // The number comes from the file, which can contain anything.
            _ => 100,
        };
    }

    // The font for a style. If the file is variable, the result has the values of the style.
    public SKTypeface FindTypeface(FontRequest request)
    {
        if (_file.Axes.IsEmpty)
        {
            return _file.Face.Typeface;
        }

        var selector = new AxisSelector(_file, FontCapabilities.Automatic, request);
        selector.SelectStyle();
        return _file.GetVariant(selector.Axes, null).Typeface;
    }

    public bool HasFullName(string name)
    {
        var typeface = _file.Face.Typeface;
        return name.Equals(typeface.PostScriptName, StringComparison.OrdinalIgnoreCase)
            || FontFile.FindFullNames(typeface).Exists(fullName => name.Equals(fullName, StringComparison.OrdinalIgnoreCase));
    }

    public bool Contains(int character)
    {
        return _file.Face.Typeface.ContainsGlyph(character);
    }

    // The header contains the number of fonts after two other numbers.
    private static ImmutableArray<AddedFont> ReadCollection(ReadOnlySpan<byte> file)
    {
        const int CountOffset = 8;
        const uint MaximumCount = 1000;
        if (file.Length < CountOffset + sizeof(uint))
        {
            return [];
        }

        var count = Math.Min(BinaryPrimitives.ReadUInt32BigEndian(file[CountOffset..]), MaximumCount);
        var fonts = ImmutableArray.CreateBuilder<AddedFont>();
        using var data = SKData.CreateCopy(file);
        for (var i = 0; i < count; i++)
        {
            if (SKTypeface.FromData(data, i) is { } typeface)
            {
                fonts.Add(new AddedFont(new WebFontFile(new FontFace(typeface), WebFontFile.DefaultMaximumVariantCount)));
            }
        }

        return fonts.DrainToImmutable();
    }

    private FontRange FindRange(uint tag, float usualValue)
    {
        return _file.FindAxis(tag) is { } axis
            ? new FontRange(axis.Minimum, axis.Maximum)
            : new FontRange(usualValue, false);
    }

    // In font files, a positive number is a slant to the left, in contrast to CSS.
    private FontRange FindSlantRange(bool isItalic)
    {
        if (_file.FindAxis(ItalicTag) is not null)
        {
            return new FontRange(0, FontRequest.ItalicSlant);
        }

        if (_file.FindAxis(SlantTag) is { } slant)
        {
            return new FontRange(-slant.Maximum, -slant.Minimum);
        }

        var angle = isItalic
            ? FontRequest.ItalicSlant
            : 0;
        return new FontRange(angle, false);
    }
}
