using System;
using System.Collections.Immutable;
using HyperText.Dom;
using HyperText.Fonts;
using HyperText.Fonts.Files;
using HyperText.Fonts.Tests;
using HyperText.Fonts.Web;
using HyperText.Style.Environment;
using SkiaSharp;
using Xunit;

namespace HyperText.Painting.Tests.Fonts;

// The properties "font-variation-settings" and "font-palette" for installed fonts. The computers
// that run the tests have different fonts, so files from the test data stand for them.
public sealed class InstalledFontVariantTests
{
    private const int VariantCount = 2;

    [Theory]
    [InlineData("font-variation-settings: 'wdth' 125")]
    [InlineData("font-variation-settings: 'wght' 900")]
    [InlineData("font-variation-settings: 'wdth' 125, 'none' 5")]
    public void SettingsChangeFont(string style)
    {
        var face = Load(TestFonts.Axes);
        var variant = FindVariant(new InstalledFontVariants(VariantCount), face, style);
        Assert.NotSame(face, variant);
        Assert.NotEqual(FindInk(face), FindInk(variant));

        // The same font from a style sheet looks the same.
        using var page = new WebFontPage(
            $"<style>@font-face {{ font-family: web; src: url({TestFonts.Axes}) }}</style><p style=\"font-family: web; font-optical-sizing: none; {style}\">e</p>");
        page.AddAll();
        Assert.Equal(FindInk(page.FindBlocks()[0].Font.Face), FindInk(variant));
    }

    // All other texts use the font that the system has chosen, which is also what Chrome does.
    [Theory]
    [InlineData("")]
    [InlineData("font-variation-settings: normal")]
    [InlineData("font-variation-settings: 'none' 5")]
    [InlineData("font-weight: 900; font-stretch: 75%")]
    [InlineData("font-palette: dark")]
    [InlineData("font-palette: --own")]
    public void OtherStylesKeepFont(string style)
    {
        var face = Load(TestFonts.Axes);
        Assert.Same(face, FindVariant(new InstalledFontVariants(VariantCount), face, style));
    }

    [Fact]
    public void NumberOfVariantsIsLimited()
    {
        var face = Load(TestFonts.Axes);
        var variants = new InstalledFontVariants(VariantCount);
        var first = FindVariant(variants, face, "font-variation-settings: 'wght' 100");
        Assert.NotSame(face, FindVariant(variants, face, "font-variation-settings: 'wght' 200"));
        Assert.Same(face, FindVariant(variants, face, "font-variation-settings: 'wght' 300"));
        Assert.Same(first, FindVariant(variants, face, "font-variation-settings: 'wght' 100"));
    }

    // The rule only applies to its own font.
    [Theory]
    [InlineData("installed", true)]
    [InlineData("other", false)]
    public void PaletteChangesColors(string family, bool isChanged)
    {
        const string Rule = "@font-palette-values --own { font-family: installed; override-colors: 3 #010203 }";
        var face = Load(TestFonts.Colors);
        var variant = FindVariant(new InstalledFontVariants(VariantCount), face, "font-palette: --own", family, Rule);
        Assert.Equal(isChanged, face != variant);
        if (isChanged)
        {
            Assert.Equal(0x030201FFu, FontPalettes.Read(variant.Typeface.GetTableData((uint)FontTableKind.ColorPalettes))!.GetColors(0)[3]);
        }
    }

    // The text of a page uses the settings, also if the page does not have any rules for fonts.
    [Fact]
    public void PageAppliesPalettesOfRules()
    {
        using var page = new WebFontPage("<style>@font-palette-values --own { font-family: Arial; override-colors: 0 red }</style><p style='font-palette: --own'>A</p>");
        Assert.Single(page.FindBlocks());
    }

    [Theory]
    [InlineData(0, new float[0])]
    [InlineData(1, new[] { 100f, 75 })]
    [InlineData(2, new[] { 700f, 87.5f })]
    [InlineData(3, new float[0])]
    public void InstanceHasValuesForAllAxes(int number, float[] expected)
    {
        byte[] table =
        [
            // The version, the place of the axes, a reserved number, the number and the size of the
            // axes, the number and the size of the instances
            0, 1, 0, 0, 0, 16, 0, 2, 0, 2, 0, 20, 0, 2, 0, 12,
            // The weight from 100 to 900
            (byte)'w', (byte)'g', (byte)'h', (byte)'t', 0, 100, 0, 0, 1, 144, 0, 0, 3, 132, 0, 0, 0, 0, 0, 0,
            // The width from 75 to 100
            (byte)'w', (byte)'d', (byte)'t', (byte)'h', 0, 75, 0, 0, 0, 100, 0, 0, 0, 100, 0, 0, 0, 0, 0, 0,
            // The name, the flags and the values of each instance
            0, 1, 0, 0, 0, 100, 0, 0, 0, 75, 0, 0,
            0, 2, 0, 0, 2, 188, 0, 0, 0, 87, 128, 0,
        ];
        var tables = new FontTables();
        tables.SetTable(FontTableKind.VariationAxes, table);
        Assert.Equal(expected.ToImmutableArray(), FontAxis.ReadInstance(tables, number));
        tables.SetTable(FontTableKind.VariationAxes, table.AsMemory(0, table.Length - 1));
        Assert.True(number == 1 || FontAxis.ReadInstance(tables, number).IsEmpty);
    }

    private static FontFace Load(string name)
    {
        using var data = SKData.CreateCopy(TestFonts.Load(name));
        return new FontFace(SKTypeface.FromData(data)!);
    }

    private static FontFace FindVariant(InstalledFontVariants variants, FontFace face, string style, string family = "installed", string rules = "")
    {
        using var page = new WebFontPage($"<style>{rules}</style><p style=\"{style}\">e</p>");
        page.Render();
        var styles = page.Renderer.Styles;
        var element = (Element)styles.Document.Body!.LastChild!;
        var palettes = new FontPaletteSelector(styles.Definitions.FontPalettes, new MediaValueContext(new StyleEnvironment(new MediaEnvironment())));
        return variants.FindVariant(face, family, styles.GetStyle(element).Style.Font, palettes);
    }

    // The visible area of a letter
    private static SKRect FindInk(FontFace face)
    {
        const float Size = 100;
        using var font = new SKFont(face.Typeface, Size);
        font.MeasureText("e", out var bounds);
        return bounds;
    }
}
