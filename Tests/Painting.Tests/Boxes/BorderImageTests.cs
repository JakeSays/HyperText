using System.Collections.Generic;
using System.Globalization;
using HyperText.Layout.Geometry;
using HyperText.Painting.Display;
using HyperText.Painting.Geometry;
using HyperText.Painting.Pages;
using HyperText.Parsing;
using HyperText.Style.Environment;
using Xunit;

namespace HyperText.Painting.Tests.Boxes;

// Images in the place of a border. Most sizes come from Chromium's tests.
public sealed class BorderImageTests
{
    private const string Gradient = "linear-gradient(red, blue)";
    private const string Box = "box-sizing: border-box; width: 100px; height: 100px; border: 10px solid; ";
    private const string Corners = "0,0 10,10; 0,90 10,100; ";

    // First the corners and the edge on the left, then those on the right, and at last the upper edge, the lower one and the middle
    [Theory]
    [InlineData("border-width: 0; border-image: " + Gradient + " 0 fill", "0,0 100,100")]
    [InlineData("border-width: 0; border-image: " + Gradient, "")]
    [InlineData("border-width: 0 0 10px; border-image: " + Gradient + " 20% fill", "0,90 100,100; 0,0 100,90")]
    [InlineData("border-image: " + Gradient + " 20%", Corners + "0,10 10,90; 90,0 100,10; 90,90 100,100; 90,10 100,90; 10,0 90,10; 10,90 90,100")]
    [InlineData("border-image: " + Gradient + " 60%", "0,0 10,10; 0,90 10,100; 90,0 100,10; 90,90 100,100")]
    [InlineData("border-image: " + Gradient + " 10 / 6", "0,0 50,50; 0,50 50,100; 50,0 100,50; 50,50 100,100")]
    [InlineData("border-image: " + Gradient + " 10 / 10 20 20 10", "0,0 33,33; 0,33 33,100; 33,0 100,33; 33,33 100,100")]
    [InlineData("border-image: " + Gradient + " 10 / 10 11px", "0,0 5,50; 0,50 5,100; 95,0 100,50; 95,50 100,100; 5,0 95,50; 5,50 95,100")]
    [InlineData("border-image: " + Gradient + " 0 0 0 25 / auto", "0,0 25,100")]
    [InlineData("border-image: " + Gradient + " 30 0 0 25 / auto", "0,0 25,30; 0,30 25,100; 25,0 100,30")]
    [InlineData("border-image: " + Gradient + " 51% / 1 / 5px 0 0 2", "-20,-5 -10,5; -20,90 -10,100; 90,-5 100,5; 90,90 100,100")]
    [InlineData("width: 250px; height: 35px; border-image: " + Gradient + " 56.1% 12.5% 43.9% 37.5% / auto", "0,0 93,20; 0,20 93,35; 219,0 250,20; 219,20 250,35; 93,0 219,20; 93,20 219,35")]
    public void ImagesConsistOfNineParts(string style, string expected)
    {
        Assert.Equal(expected, FindPieces($"<div style='{Box}{style}'></div>"));
    }

    // The upper edge has 80 pixels, and a tile 30.
    [Theory]
    [InlineData("round", "10,0 90,10 with 27x10 at 10,0 every 27x10")]
    [InlineData("repeat", "10,0 90,10 with 30x10 at 35,0 every 30x10")]
    [InlineData("space", "10,0 90,10 with 30x10 at 17,0 every 37x10")]
    [InlineData("stretch round", "10,0 90,10")]
    public void EdgesRepeat(string repeat, string expected)
    {
        const string Markup = $"<div style='{Box}border-bottom-width: 0; border-image: {Gradient} 10 35 / 1 0; border-image-repeat: ";
        Assert.Equal(expected, FindPieces(Markup + repeat + "; padding: 0 10px; margin-right: 0; border-image-width: 1 10px 0'></div>").Split("; ")[^1]);
    }

    // If the image is missing, the usual border is visible.
    [Theory]
    [InlineData("border-image: url(missing.png) 10", true)]
    [InlineData("border-image: none", true)]
    [InlineData("border-image: linear-gradient(red, blue) 10", false)]
    public void MissingImagesShowTheBorder(string style, bool hasBorder)
    {
        var hasRing = false;
        foreach (var step in Draw($"<div style='{Box}{style}'></div>").Steps)
        {
            hasRing |= step is RingStep;
        }

        Assert.Equal(hasBorder, hasRing);
    }

    // The image covers both lines together, and each line displays a part of it.
    [Fact]
    public void LinesShareAnImage()
    {
        const string Style = "font: 10px/20px Arial; border: 2px solid; border-image: " + Gradient + " 40% 10 / 2px 0";
        const string Markup = $"<div style='width: 60px'><span style='{Style}'><img width=50 height=10 alt=''><br><img width=30 height=10 alt=''></span></div>";
        var clips = new List<string>();
        foreach (var step in Draw(Markup).Steps)
        {
            if (step is ClipStep { IsInverted: false } clip)
            {
                clips.Add(Describe(clip.Shape.Rect, false));
            }
        }

        Assert.Equal(["0 52", "0 32"], clips);
        Assert.Equal(["0 84", "0 84", "-52 32", "-52 32"], FindWidths(Markup));
    }

    [Fact]
    public void MasksHaveNineParts()
    {
        const string Markup = $"<div style='{Box}-webkit-mask-box-image: {Gradient} 20% / 10px'></div>";
        Assert.Equal(Corners + "0,10 10,90; 90,0 100,10; 90,90 100,100; 90,10 100,90; 10,0 90,10; 10,90 90,100; 10,10 90,90", FindPieces(Markup));
        Assert.Contains(Draw(Markup).Steps, static step => step is LayerStep { BlendMode: PaintBlendMode.Mask });
        Assert.Equal("0,0 100,100", FindPieces($"<div style='{Box}-webkit-mask-box-image: {Gradient}'></div>"));
    }

    private static string FindPieces(string markup)
    {
        var pieces = new List<string>();
        foreach (var step in Draw(markup).Steps)
        {
            if (step is not FillStep { Fill: TransformedFill or PatternFill } fill)
            {
                continue;
            }

            var piece = Describe(fill.Shape.Rect, true);
            if (fill.Fill is PatternFill pattern)
            {
                var tile = pattern.Tile;
                piece += string.Create(
                    CultureInfo.InvariantCulture,
                    $" with {tile.Width:0}x{tile.Height:0} at {tile.Left:0},{tile.Top:0} every {pattern.Distance.X:0}x{pattern.Distance.Y:0}");
            }

            pieces.Add(piece);
        }

        return string.Join("; ", pieces);
    }

    private static List<string> FindWidths(string markup)
    {
        var widths = new List<string>();
        foreach (var step in Draw(markup).Steps)
        {
            if (step is FillStep { Fill: TransformedFill } fill)
            {
                widths.Add(Describe(fill.Shape.Rect, false));
            }
        }

        return widths;
    }

    private static string Describe(PaintRect rect, bool isWhole)
    {
        return isWhole
            ? string.Create(CultureInfo.InvariantCulture, $"{rect.Left},{rect.Top} {rect.Right},{rect.Bottom}")
            : string.Create(CultureInfo.InvariantCulture, $"{rect.Left} {rect.Right}");
    }

    private static DisplayList Draw(string markup)
    {
        const int Width = 400;
        const int Height = 300;
        var cancellationToken = TestContext.Current.CancellationToken;
        var document = new HtmlParser(new HtmlParserOptions())
            .ParseDocument("<!DOCTYPE html><style>body { margin: 0 }</style>" + markup, cancellationToken)
            .Document;
        using var renderer = new PageRenderer(document, new StyleEnvironment(new MediaEnvironment(), fonts: PageRenderer.CreateMeasurer()));
        var size = new PhysicalSize(LayoutUnit.FromPixels(Width), LayoutUnit.FromPixels(Height));
        return renderer.Render(size, size, cancellationToken).DisplayList;
    }
}
