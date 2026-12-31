using System.Linq;
using HyperText.Layout.Text;
using Xunit;

namespace HyperText.Layout.Tests;

public sealed class ShapedTextComparisonTests
{
    private static readonly AhemFont Font = new(16);

    [Theory]
    [InlineData("abcdef", "abcdef", 6, 6)]
    [InlineData("abcdef", "abXdef", 2, 3)]
    [InlineData("abcdef", "abXXXcdef", 2, 4)]
    [InlineData("abcdef", "cdef", 0, 4)]
    [InlineData("abcdef", "abcd", 4, 0)]
    [InlineData("aaa", "aaaa", 3, 3)]
    [InlineData("abc", "xyz", 0, 0)]
    [InlineData("abbc", "abbd", 3, 0)]
    public void EqualCharactersCountInBothDirections(string first, string second, int startCount, int endCount)
    {
        foreach (var isRightToLeft in new[] { false, true })
        {
            var firstShape = CreateShape(first, 0, isRightToLeft);
            var secondShape = CreateShape(second, 5, isRightToLeft);
            Assert.Equal(startCount, firstShape.CountEqualCharacters(secondShape, false));
            Assert.Equal(endCount, firstShape.CountEqualCharacters(secondShape, true));
            Assert.Equal(startCount, secondShape.CountEqualCharacters(firstShape, false));
            Assert.Equal(endCount, secondShape.CountEqualCharacters(firstShape, true));
        }
    }

    [Fact]
    public void CharacterWithSeveralGlyphsCountsAsWhole()
    {
        // The first character has two glyphs, and only one of them is equal.
        var first = CreateShape([1, 2, 3], [0, 0, 1], 2);
        var second = CreateShape([1, 9, 3], [0, 0, 1], 2);
        Assert.Equal(0, first.CountEqualCharacters(second, false));
        Assert.Equal(1, first.CountEqualCharacters(second, true));

        var third = CreateShape([9, 2, 3], [0, 0, 1], 2);
        Assert.Equal(0, first.CountEqualCharacters(third, false));
        Assert.Equal(1, first.CountEqualCharacters(third, true));
    }

    [Fact]
    public void DirectionsAreNeverEqual()
    {
        Assert.Equal(0, CreateShape("a", 0, false).CountEqualCharacters(CreateShape("a", 0, true), false));
    }

    [Fact]
    public void MovedTextKeepsGlyphs()
    {
        var shape = CreateShape("abcdef", 3, false).Slice(5, 8);
        var moved = shape.Move(10);
        Assert.True(moved.HasSameGlyphs(shape));
        Assert.Equal(15, moved.Start);
        Assert.Equal(18, moved.End);
        Assert.Equal(16, moved.Parts[0].GetCharacter(1));
        Assert.Equal(shape.GetPosition(6), moved.GetPosition(16));

        var slice = moved.Slice(16, 17);
        Assert.Equal(1, slice.Parts[0].Count);
        Assert.Equal('d', slice.Parts[0].Glyphs[0].Index);
        Assert.False(slice.HasSameGlyphs(shape));
    }

    [Fact]
    public void MovedTextCanGetSpacing()
    {
        var moved = CreateShape("abc", 0, false).Move(7);
        var wide = moved.AddSpacing(static (character, _) => new GlyphSpacing(0, character));
        Assert.Equal([7, 8, 9], Enumerable.Range(0, 3).Select(index => wide.Parts[0].GetCharacter(index)));
        Assert.Equal([1007, 1008, 1009], wide.Parts[0].Glyphs.ToArray().Select(static glyph => glyph.Advance));
    }

    private static ShapedText CreateShape(string text, int start, bool isRightToLeft)
    {
        const int Advance = 1000;
        var glyphs = new ShapedGlyph[text.Length];
        for (var i = 0; i < glyphs.Length; i++)
        {
            var index = isRightToLeft
                ? glyphs.Length - 1 - i
                : i;
            glyphs[i] = new ShapedGlyph(text[index], Advance, start + index, true);
        }

        return new ShapedText(start, start + text.Length, isRightToLeft, [new GlyphPart(new GlyphRun(Font, null, false, glyphs, null))]);
    }

    private static ShapedText CreateShape(ushort[] glyphs, int[] characters, int length)
    {
        var shapedGlyphs = glyphs.Zip(characters, static (glyph, character) => new ShapedGlyph(glyph, 1000, character, true)).ToArray();
        return new ShapedText(0, length, false, [new GlyphPart(new GlyphRun(Font, null, false, shapedGlyphs, null))]);
    }
}
