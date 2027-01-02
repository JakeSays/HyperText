using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using HyperText.Layout;
using HyperText.Layout.Svg;
using HyperText.Parsing;
using Xunit;

namespace HyperText.Fonts.Tests;

public sealed class TextMeasurerTests
{
    [Theory]
    [InlineData("font: 20px sans-serif", "A longer text, for kerning: AVAT")]
    [InlineData("font: bold 13px serif; letter-spacing: 2px", "three words here")]
    [InlineData("font: 15px sans-serif; word-spacing: 0.5em", " four words with spaces ")]
    [InlineData("font: italic 40px monospace", "漢字 and a")]
    public async Task ATextHasTheSameWidthAsOnAPage(string style, string text)
    {
        var fonts = new FontCollection();
        using var measurer = new TextMeasurer(fonts);
        var size = measurer.FindFont(style).Measure(text);

        var markup = $"<body style='white-space: pre'><span style='{style}'>{text}</span>";
        var document = new HtmlParser(new HtmlParserOptions()).ParseDocument(markup, TestContext.Current.CancellationToken).Document;
        using var engine = new LayoutEngine(document, fonts);
        var page = await engine.Layout(new RectangleF(0, 0, 2000, 500), TestContext.Current.CancellationToken);
        var bounds = page.FindBounds(document.FindElementsByTagName("span").Single())!.Value;
        Assert.Equal(bounds.Width, size.Width, 0.05);
        Assert.InRange(size.InkBounds.Right, size.Width / 2, size.Width + 10);
        Assert.True(size.InkBounds.Top < 0);
    }

    // The fonts that were found before keep their properties.
    [Fact]
    public void SeveralFontsAreIndependent()
    {
        using var measurer = new TextMeasurer(new FontCollection());
        var small = measurer.FindFont("font: 10px sans-serif");
        var width = small.Measure("text").Width;
        var large = measurer.FindFont("font: 40px sans-serif");
        Assert.Equal(width, small.Measure("text").Width);
        Assert.Equal(width * 4, large.Measure("text").Width, 4.0);
        Assert.Equal(small.Ascent * 4, large.Ascent, 4.0);
        Assert.True(large.Descent > small.Descent);
    }

    [Fact]
    public void AStyleWithoutAFontHasTheDefault()
    {
        var fonts = new FontCollection();
        using var measurer = new TextMeasurer(fonts, "monospace");
        var expected = measurer.FindFont("font-family: monospace; font-size: 20px").Measure("iiii").Width;
        Assert.Equal(expected, measurer.FindFont("font-size: 20px").Measure("iiii").Width);
        Assert.NotEqual(expected, measurer.FindFont("font-size: 20px; font-family: serif").Measure("iiii").Width);
    }

    [Fact]
    public void SpacesAreWideAndInvisible()
    {
        using var measurer = new TextMeasurer(new FontCollection());
        var font = measurer.FindFont("font: 20px sans-serif");
        var space = font.Measure("  ");
        Assert.True(space.Width > 0);
        Assert.True(space.InkBounds.IsEmpty);
        Assert.Equal(0, font.Measure("").Width);
    }

    [Fact]
    public void TheLinesOfAFontAreInOrder()
    {
        using var measurer = new TextMeasurer(new FontCollection());
        var font = measurer.FindFont("font: 50px sans-serif");
        Assert.Equal(0, font.FindBaselineDistance(SvgBaseline.Alphabetic));
        Assert.Equal(font.Ascent, font.FindBaselineDistance(SvgBaseline.TextTop));
        Assert.Equal(-font.Descent, font.FindBaselineDistance(SvgBaseline.TextBottom));
        Assert.InRange(font.FindBaselineDistance(SvgBaseline.XMiddle), 5, 25);
        Assert.InRange(font.FindBaselineDistance(SvgBaseline.Hanging), 30, font.Ascent);
        Assert.Throws<ArgumentOutOfRangeException>(() => font.FindBaselineDistance((SvgBaseline)100));
    }
}
