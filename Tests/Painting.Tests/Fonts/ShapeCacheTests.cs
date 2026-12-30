using System.Collections.Generic;
using System.Linq;
using HyperText.Layout.Text;
using HyperText.Painting.Display;
using HyperText.Painting.Fonts;
using HyperText.Style;
using Xunit;

namespace HyperText.Painting.Tests.Fonts;

public sealed class ShapeCacheTests
{
    [Fact]
    public void SameTextKeepsGlyphsAtOtherPlace()
    {
        var fonts = CreateFonts();
        var first = fonts.Shape("one two\nthree", 0, 7, ComputedStyle.Initial, false);
        var second = fonts.Shape("more\none two\nthree", 5, 12, ComputedStyle.Initial, false);
        Assert.True(second.HasSameGlyphs(first));
        Assert.Equal(5, second.Start);
        Assert.Equal(12, second.End);
        Assert.Equal(5, second.Parts[0].GetCharacter(0));
    }

    [Fact]
    public void NothingIsKeptBeforeDocumentChanges()
    {
        var fonts = new SkiaFontProvider();
        var first = fonts.Shape("one two", 0, 7, ComputedStyle.Initial, false);
        var second = fonts.Shape("one two", 0, 7, ComputedStyle.Initial, false);
        Assert.False(second.HasSameGlyphs(first));
    }

    [Fact]
    public void KeptDrawingMovesWithText()
    {
        var fonts = CreateFonts();
        var first = fonts.Shape("one", 0, 3, ComputedStyle.Initial, false);
        var blocks = GlyphBlock.GetBlocks(first);
        var second = fonts.Shape("a\none", 2, 5, ComputedStyle.Initial, false);
        Assert.NotEmpty(blocks);
        Assert.True(blocks == GlyphBlock.GetBlocks(second));
    }

    // Digits have the script of the letters before them, so the same digits can have other glyphs.
    [Theory]
    [InlineData("abc\n123", "\u0627\u0628\n123")]
    [InlineData("\u0627\u0628\n123", "abc\n123")]
    [InlineData("abc\n(1) x", "\u05D0\n(1) x")]
    // The letters of these scripts connect with their neighbors.
    [InlineData("\u0628\u0628\u0628", "\u0628 \u0628\u0628")]
    [InlineData("a\u0628\u0628", "\u0628\u0628\u0628")]
    [InlineData("\u0628\u200B\u0628", " \u200B\u0628")]
    public void KeptGlyphsAreLikeNewOnes(params string[] texts)
    {
        var fonts = CreateFonts();
        foreach (var isRightToLeft in new[] { false, true })
        {
            foreach (var text in texts)
            {
                CheckAllParts(fonts, text, isRightToLeft);
            }
        }
    }

    [Theory]
    [InlineData("one", 0, 3, true)]
    [InlineData("one two", 4, 7, true)]
    [InlineData("a\u200Bone\u00AD\nb", 2, 5, true)]
    [InlineData("\uFFFCone\uFFFC", 1, 4, true)]
    [InlineData("\u0628one", 1, 4, false)]
    [InlineData("one\u200B\u0628", 0, 3, false)]
    [InlineData("\u0628\u064E one", 3, 6, true)]
    [InlineData("\u0628\u064Eone", 2, 5, false)]
    public void ConnectedLettersInfluenceTheirNeighbors(string text, int start, int end, bool isIndependent)
    {
        Assert.Equal(isIndependent, ShapeCache.IsIndependent(text, start, end, LineEdges.None));
    }

    [Theory]
    [InlineData("a\u300Cb\u300D", 1, 4, 0, true)]
    [InlineData("(\u300Cb\u300D", 1, 4, 0, false)]
    [InlineData("a\u300Cb\u300D)", 1, 4, 0, false)]
    [InlineData("(b)", 1, 2, 0, true)]
    [InlineData("a\u300Cb\u300D", 1, 4, 1, true)]
    [InlineData("a\u300Cb\u300D", 1, 4, 2, false)]
    [InlineData("a\u300Cb\u300D", 1, 4, 4, false)]
    [InlineData("abc", 1, 2, 4, true)]
    public void PunctuationDependsOnNeighborsAndEdges(string text, int start, int end, int edges, bool isIndependent)
    {
        Assert.Equal(isIndependent, ShapeCache.IsIndependent(text, start, end, (LineEdges)edges));
    }

    // Beyond the limit, the cache starts again, so it only affects the speed.
    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void LimitDoesNotChangeGlyphs(int maximumLength)
    {
        var fonts = new SkiaFontProvider(maximumCachedLength: maximumLength);
        fonts.KeepShapes();
        CheckAllParts(fonts, "ab, ab ab", false);
    }

    private static SkiaFontProvider CreateFonts()
    {
        var fonts = new SkiaFontProvider();
        fonts.KeepShapes();
        return fonts;
    }

    // Many of the parts are equal, but they have other neighbors.
    private static void CheckAllParts(SkiaFontProvider fonts, string text, bool isRightToLeft)
    {
        for (var start = 0; start < text.Length; start++)
        {
            for (var end = start + 1; end <= text.Length; end++)
            {
                var kept = fonts.Shape(text, start, end, ComputedStyle.Initial, isRightToLeft);
                var expected = new SkiaFontProvider().Shape(text, start, end, ComputedStyle.Initial, isRightToLeft);
                Assert.Equal(Describe(expected), Describe(kept));
            }
        }
    }

    private static List<string> Describe(ShapedText text)
    {
        return
        [
            .. text.Parts.SelectMany(static part => Enumerable.Range(0, part.Count).Select(index =>
                $"{part.GetCharacter(index)} {part.Glyphs[index].Index} {part.Glyphs[index].Advance} {part.Glyphs[index].IsSafeToBreakBefore}")),
        ];
    }
}
