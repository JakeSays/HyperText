using HyperText.Layout.Text;
using Xunit;

namespace HyperText.Layout.Tests;

public sealed class TextTransformerTests
{
    // The places of the letters in the document, for example for the selection. The last one is
    // that of the end.
    [Theory]
    [InlineData("a\u00DFb", "", "uppercase", "ASSB", new[] { 0, 1, 1, 2, 3 })]
    [InlineData("\uD83D\uDE00\u00DF", "", "uppercase", "\uD83D\uDE00SS", new[] { 0, 0, 2, 2, 3 })]
    [InlineData("I\u0307aB", "tr", "lowercase", "iab", new[] { 0, 2, 3, 4 })]
    [InlineData("\u00CCa", "lt", "lowercase", "i\u0307\u0300a", new[] { 0, 0, 0, 1, 2 })]
    public void LettersKeepTheirPlaces(string text, string language, string transform, string expected, int[] origins)
    {
        using var page = new UpdatedPage($"<p id=x lang='{language}' style='text-transform: {transform}'>x</p>");
        var style = page.GetBox("x").Style;
        var transformedText = TextTransformer.Transform(text, style);

        Assert.Equal(expected, transformedText);
        Assert.Equal(origins, TextTransformer.FindOrigins(text, style, transformedText));
    }
}
