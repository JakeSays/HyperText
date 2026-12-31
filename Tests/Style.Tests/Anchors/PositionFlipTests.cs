using System;
using System.Linq;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Style.Anchors;
using Xunit;

namespace HyperText.Style.Tests.Anchors;

public sealed class PositionFlipTests
{
    // The sides are those whose values end up at the start and end along the lines, and then at
    // those across them.
    [Theory]
    [InlineData("flip-inline", "InlineEnd InlineStart BlockStart BlockEnd")]
    [InlineData("flip-block", "InlineStart InlineEnd BlockEnd BlockStart")]
    [InlineData("flip-start", "BlockStart BlockEnd InlineStart InlineEnd")]
    [InlineData("flip-block flip-inline", "InlineEnd InlineStart BlockEnd BlockStart")]
    [InlineData("flip-block flip-start", "BlockEnd BlockStart InlineStart InlineEnd")]
    [InlineData("flip-start flip-inline", "BlockEnd BlockStart InlineStart InlineEnd")]
    [InlineData("flip-start flip-block", "BlockStart BlockEnd InlineEnd InlineStart")]
    [InlineData("flip-x", "InlineEnd InlineStart BlockStart BlockEnd")]
    [InlineData("flip-y", "InlineStart InlineEnd BlockEnd BlockStart")]
    public void SidesChange(string changes, string sources)
    {
        var flip = Create(changes, true);
        CssLogicalSide[] sides = [CssLogicalSide.InlineStart, CssLogicalSide.InlineEnd, CssLogicalSide.BlockStart, CssLogicalSide.BlockEnd];
        var expected = sources.Split(' ').Select(Enum.Parse<CssLogicalSide>).ToArray();

        // The declarations of the flipped position get the value of the original side.
        var actual = sides.Select(side => sides.First(source => flip.FindSource(source) == side)).ToArray();
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void ScreenDirectionsDependOnTheLines()
    {
        Assert.Equal(Create("flip-inline", true), Create("flip-x", true));
        Assert.Equal(Create("flip-block", false), Create("flip-x", false));
        Assert.Equal(Create("flip-inline", false), Create("flip-y", false));
    }

    [Theory]
    [InlineData("flip-block flip-block")]
    [InlineData("flip-start flip-start")]
    [InlineData("flip-x flip-inline")]
    public void SomeChangesCancelEachOther(string changes)
    {
        Assert.True(Create(changes, true).IsNone);
    }

    private static PositionFlip Create(string changes, bool isHorizontal)
    {
        var flip = default(PositionFlip);
        foreach (var change in changes.Split(' '))
        {
            var word = change switch
            {
                "flip-block" => CssValueKeyword.FlipBlock,
                "flip-inline" => CssValueKeyword.FlipInline,
                "flip-start" => CssValueKeyword.FlipStart,
                "flip-x" => CssValueKeyword.FlipX,
                "flip-y" => CssValueKeyword.FlipY,
                _ => throw new ArgumentException($"The change '{change}' is not defined.", nameof(changes)),
            };
            flip = flip.Add(word, isHorizontal);
        }

        return flip;
    }
}
