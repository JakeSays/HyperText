using System.Linq;
using HyperText.Css.Values;
using HyperText.Painting.Fonts;
using Xunit;

namespace HyperText.Painting.Tests.Fonts;

public sealed class CharacterSetTests
{
    // The ranges can overlap and have any order.
    [Fact]
    public void RangesAreUnited()
    {
        CssValue[] ranges =
        [
            new CssUnicodeRangeValue(50, 60),
            new CssUnicodeRangeValue(10, 20),
            new CssUnicodeRangeValue(15, 30),
            new CssUnicodeRangeValue(31, 35),
            new CssUnicodeRangeValue(12, 13),
        ];
        var characters = CharacterSet.Create(new CssListValue(CssListSeparator.Comma, [.. ranges]))!;
        var expected = Enumerable.Range(10, 26).Concat(Enumerable.Range(50, 11));
        Assert.Equal(expected, Enumerable.Range(0, 100).Where(characters.Contains));
    }

    [Fact]
    public void MissingValueMeansAllCharacters()
    {
        Assert.Null(CharacterSet.Create(null));
    }
}
