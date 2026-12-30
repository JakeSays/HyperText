using System;
using System.Collections.Immutable;
using HyperText.Painting.Fonts.Web;
using HyperText.Painting.Skia;
using SkiaSharp;
using Xunit;

namespace HyperText.Painting.Tests.Fonts;

public sealed class FontPaletteTests
{
    private const string Font = "@font-face { font-family: web; src: url(colors.ttf) }";

    // Two palettes with two colors each. The second one is for a dark background.
    private static readonly byte[] Table =
    [
        // The version, and the numbers of colors, palettes and records
        0, 1, 0, 2, 0, 2, 0, 4,
        // The place of the records, and the first record of each palette
        0, 0, 0, 28, 0, 0, 0, 2,
        // The places of the kinds and of the names, which are missing
        0, 0, 0, 44, 0, 0, 0, 0, 0, 0, 0, 0,
        // The records with the order blue, green, red, alpha
        1, 2, 3, 255, 4, 5, 6, 255, 7, 8, 9, 255, 10, 11, 12, 128,
        // The kinds
        0, 0, 0, 1, 0, 0, 0, 2,
    ];

    [Fact]
    public void TableHasPalettes()
    {
        var palettes = FontPalettes.Read(Table)!;
        Assert.Equal([0x010203FF, 0x040506FF], palettes.GetColors(0));
        Assert.Equal([0x070809FF, 0x0A0B0C80], palettes.GetColors(1));
        Assert.Equal(palettes.GetColors(0), palettes.GetColors(5));
        Assert.Equal(0, palettes.FindForBackground(false));
        Assert.Equal(1, palettes.FindForBackground(true));
    }

    [Fact]
    public void IncompleteTableIsDamaged()
    {
        const int KindSize = 8;
        for (var length = 0; length < Table.Length - KindSize; length++)
        {
            Assert.Null(FontPalettes.Read(Table.AsSpan(0, length)));
        }
    }

    [Fact]
    public void NewTableHasSinglePalette()
    {
        ImmutableArray<uint> colors = [0x01020304, 0xFFFFFFFF, 0];
        var palettes = FontPalettes.Read(FontPalettes.CreateTable(colors))!;
        Assert.Equal(colors, palettes.GetColors(0));
        Assert.Equal(colors, palettes.GetColors(1));
        Assert.Null(palettes.FindForBackground(false));
    }

    // The rule only applies to its own font.
    [Theory]
    [InlineData("web", "font-palette: --own", true)]
    [InlineData("web", "font-palette: --other", false)]
    [InlineData("web", "", false)]
    [InlineData("another", "font-palette: --own", false)]
    public void RuleChangesColors(string family, string style, bool isChanged)
    {
        var rule = $"@font-palette-values --own {{ font-family: {family}; override-colors: 3 #010203, 7 #010203 }}";
        using var page = new WebFontPage($"<style>{Font}{rule}</style><p style='font-family: web; font-size: 40px; {style}'>A</p>");
        page.AddAll();
        using var bitmap = new SKBitmap(40, 40);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        SkiaPainter.Draw(canvas, page.Render().DisplayList);
        canvas.Flush();
        Assert.Equal(isChanged, bitmap.GetPixel(30, 20) == new SKColor(1, 2, 3));
        Assert.NotEqual(SKColors.White, bitmap.GetPixel(30, 20));
    }
}
