using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HyperText.Fonts;
using HyperText.Fonts.Files;
using HyperText.Fonts.Tests;
using SkiaSharp;
using Xunit;

namespace HyperText.Painting.Tests.Fonts;

public sealed class FontFaceTests
{
    private const uint WeightTag = 0x77676874;

    // The library reads the outlines in another way if all axes have their normal values.
    [Theory]
    [InlineData(400, true)]
    [InlineData(400.001f, true)]
    [InlineData(900, false)]
    public void VariantHasOutlines(float weight, bool isSame)
    {
        var face = CreateFace(TestFonts.Axes);
        for (var i = 0; i < 20; i++)
        {
            var variant = face.CreateVariant(new SortedDictionary<uint, float> { [WeightTag] = weight })!;
            foreach (var letter in "etx")
            {
                var outline = GetOutline(variant.Typeface, letter);
                Assert.NotEmpty(outline);
                Assert.Equal(isSame, outline == GetOutline(face.Typeface, letter));
            }
        }
    }

    // A PDF file only contains the necessary glyphs.
    [Theory]
    [InlineData(TestFonts.MarkA, 'A', false)]
    [InlineData(TestFonts.Pass, 'P', false)]
    [InlineData(TestFonts.Axes, 'e', true)]
    public void SubsetHasSameOutlines(string name, char letter, bool isVariable)
    {
        var face = CreateFace(name);
        if (isVariable)
        {
            // A font with axes always stays complete.
            Assert.Null(face.CreateSubset([1]));
            face = face.CreateVariant(new SortedDictionary<uint, float> { [WeightTag] = 700 })!;
        }

        var glyph = face.Typeface.GetGlyph(letter);
        for (var i = 0; i < 20; i++)
        {
            using var subset = face.CreateSubset([glyph])!;
            using var font = new SKFont(subset, 100) { Hinting = SKFontHinting.None };
            using var path = font.GetGlyphPath(glyph);
            Assert.Equal(GetOutline(face.Typeface, letter), path.ToSvgPathData());
        }
    }

    // Each message has fonts of its own, so nothing of them can stay when the user opens the next
    // one.
    [Fact]
    public void FontsLeaveMemory()
    {
        var references = CreateAndForgetPage();
        for (var i = 0; i < 5; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        Assert.NotEmpty(references);
        Assert.All(references, static reference => Assert.False(reference.IsAlive));
    }

    // The compiler must not keep any of the objects in a local variable of the test.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static List<WeakReference> CreateAndForgetPage()
    {
        const string Rules = "@font-face { font-family: web; src: url(mark-a.ttf); unicode-range: U+41 } @font-face { font-family: variable; src: url(axes.ttf) }";
        const string Text = "<p style='font-family: web'>A\uFE0F</p><p style='font-family: variable; font-weight: 700'>e</p>";
        using var page = new WebFontPage($"<style>{Rules}</style>{Text}<p>Arial</p>");
        page.AddAll();
        var references = new List<WeakReference>();
        foreach (var block in page.FindBlocks())
        {
            references.Add(new WeakReference(block.Font));
            references.Add(new WeakReference(block.Font.GetShapingFont(EmojiStyle.Any)));
            if (block.Font.Face.Typeface.FamilyName is "MarkA" or "RobotoExtremo")
            {
                references.Add(new WeakReference(block.Font.Face));
                references.Add(new WeakReference(block.Font.Face.Typeface));
            }
        }

        return references;
    }

    private static FontFace CreateFace(string name)
    {
        var tables = FontUnpacker.Read(TestFonts.Load(name), 1_000_000)!;
        using var data = SKData.CreateCopy(tables.CreateFile());
        return new FontFace(SKTypeface.FromData(data));
    }

    private static string GetOutline(SKTypeface typeface, char letter)
    {
        using var font = new SKFont(typeface, 100) { Hinting = SKFontHinting.None };
        using var path = font.GetGlyphPath(typeface.GetGlyph(letter));
        return path.ToSvgPathData();
    }
}
