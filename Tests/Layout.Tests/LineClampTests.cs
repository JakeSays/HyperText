using System;
using System.Linq;
using HyperText.Layout.Inline;
using Xunit;

namespace HyperText.Layout.Tests;

public sealed class LineClampTests
{
    private const string StyleSheet = ".limited { display: -webkit-box; -webkit-box-orient: vertical; -webkit-line-clamp: 2; width: 100px }";

    // The first documents show one rule for "-webkit-line-clamp" each, and the others are random.
    [Fact]
    public void LineClampsAreLikeInChrome()
    {
        ElementPlaces.CheckFile("LineClamps.txt");
    }

    // Only the last line within the limit ends with an ellipsis, and only if something follows.
    [Theory]
    [InlineData("a<br>b", 0)]
    [InlineData("a<br>b<br>", 0)]
    [InlineData("a<br>b<br>c", 1)]
    [InlineData("<p id=x>a<br>b</p><p>c</p>", 1)]
    [InlineData("<p id=x>a<br>b</p><p></p>", 1)]
    [InlineData("<p id=x>a<br>b</p>", 0)]
    public void EllipsisIsInLastLine(string content, int expected)
    {
        var markup = content.Contains("id=x", StringComparison.Ordinal)
            ? $"<div class=limited>{content}</div>"
            : $"<div class=limited id=x>{content}</div>";
        using var page = new UpdatedPage(markup, StyleSheet);
        var ellipses = page.GetBox("x").LastResult!.Box.Lines.Count(static item => item.Kind is LineItemKind.GeneratedText);
        Assert.Equal(expected, ellipses);
    }
}
