using System.Collections.Generic;
using System.Linq;
using HyperText.Layout.Text;
using Xunit;

namespace HyperText.Layout.Tests;

// Cuts texts into pieces, as the lines do.
public sealed class ShapedTextSliceTests
{
    private const int Start = 3;
    private static readonly AhemFont Font = new(16);

    // Several characters can share a glyph, and one character can have several. The first
    // characters of the glyphs are given for each part.
    public static TheoryData<int[][], int> Texts { get; } = new()
    {
        { [[3, 4, 5]], 6 },
        { [[3], [4], [5], [6]], 7 },
        { [[3, 3, 4], [6, 6, 9], [10]], 13 },
        { [[3, 5], [5, 5], [8, 9, 9, 11]], 12 },
    };

    [Theory]
    [MemberData(nameof(Texts))]
    public void SliceHasGlyphsOfItsCharacters(int[][] parts, int end)
    {
        foreach (var isRightToLeft in new[] { false, true })
        {
            var shape = CreateShape(parts, end, isRightToLeft);
            var characters = FindCharacters(shape);
            for (var first = Start; first <= end; first++)
            {
                for (var last = first; last <= end; last++)
                {
                    var slice = shape.Slice(first, last);
                    Assert.Equal(characters.Where(character => character >= first && character < last), FindCharacters(slice));
                    Assert.DoesNotContain(slice.Parts, static part => part.Count == 0);
                    Assert.Equal(first, slice.Start);
                    Assert.Equal(last, slice.End);
                }
            }
        }
    }

    // The slice of a slice does not contain anything outside of it.
    [Fact]
    public void SliceCanBeCutAgain()
    {
        var shape = CreateShape([[3, 4, 5], [6, 7, 8]], 9, false).Move(10);
        var slice = shape.Slice(14, 18).Slice(15, 17);
        Assert.Equal([15, 16], FindCharacters(slice));
        Assert.Equal(2, slice.Parts.Length);
    }

    private static List<int> FindCharacters(ShapedText shape)
    {
        var characters = new List<int>();
        foreach (var part in shape.Parts)
        {
            for (var i = 0; i < part.Count; i++)
            {
                characters.Add(part.GetCharacter(i));
            }
        }

        return characters;
    }

    // The glyphs of a text from right to left have the opposite order.
    private static ShapedText CreateShape(int[][] parts, int end, bool isRightToLeft)
    {
        const int Advance = 1000;
        var glyphParts = new List<GlyphPart>();
        foreach (var part in parts)
        {
            var glyphs = part.Select(character => new ShapedGlyph((ushort)character, Advance, character, true));
            var ordered = isRightToLeft
                ? glyphs.Reverse()
                : glyphs;
            glyphParts.Add(new GlyphPart(new GlyphRun(Font, null, false, [.. ordered], null)));
        }

        if (isRightToLeft)
        {
            glyphParts.Reverse();
        }

        return new ShapedText(Start, end, isRightToLeft, [.. glyphParts]);
    }
}
