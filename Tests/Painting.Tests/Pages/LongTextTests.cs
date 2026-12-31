using System;
using System.Diagnostics;
using System.Linq;
using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Pages;

// Texts with tens of thousands of lines. The time must not grow with the square of their number.
public sealed class LongTextTests
{
    private const int LineCount = 40_000;
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(20);

    [Theory]
    [InlineData("")]
    [InlineData("background: linear-gradient(red, blue)")]
    [InlineData("border: 1px solid")]
    [InlineData("outline: 1px solid")]
    [InlineData("text-emphasis: dot")]
    [InlineData("font-size: 0; text-emphasis: dot")]
    [InlineData("text-decoration: underline; text-decoration-inset: 1px")]
    [InlineData("direction: rtl; unicode-bidi: bidi-override")]
    public void PageAppearsSoon(string style)
    {
        // The last character is not Latin, because marks then depend on the characters and not on
        // the glyphs.
        var text = string.Concat(Enumerable.Repeat("aaaa ", LineCount));
        var start = Stopwatch.GetTimestamp();
        using var page = new DrawnPage($"<div style='width: 30px'><span style='{style}'>{text}\u4E00</span></div>");
        var time = Stopwatch.GetElapsedTime(start);
        Assert.True(time < Limit, $"The page needed {time.TotalSeconds:F1} seconds.");
    }
}
