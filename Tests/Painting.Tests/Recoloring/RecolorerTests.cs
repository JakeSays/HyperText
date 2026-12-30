using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using HyperText.Css.Colors;
using HyperText.Layout.Geometry;
using HyperText.Painting.Display;
using HyperText.Painting.Pages;
using HyperText.Painting.Recoloring;
using HyperText.Parsing;
using HyperText.Style.Environment;
using Xunit;

namespace HyperText.Painting.Tests.Recoloring;

public sealed class RecolorerTests
{
    private const string Reset = "<!DOCTYPE html><style>body { margin: 0; font-size: 20px } div { height: 40px }</style>";

    private static readonly PaintColor DarkBackground = Parse(0xFF202020);
    private static readonly PaintColor LightText = Parse(0xFFE0E0E0);

    [Fact]
    public void WhiteAndBlackAreExchanged()
    {
        var steps = Render("<div>a</div>");
        Assert.Equal(DarkBackground, FindFills(steps)[0]);
        Assert.Equal(LightText, FindTexts(steps)[0]);
    }

    // The colors have to be as readable as in the message, but at most as much as a standard demands.
    [Theory]
    [InlineData("color: #0000ee")]
    [InlineData("color: red")]
    [InlineData("color: #666")]
    [InlineData("color: #767676")]
    [InlineData("background: #fff3cd; color: #664d03")]
    [InlineData("background: #ffd700; color: black")]
    [InlineData("background: #ff6600; color: white")]
    [InlineData("background: #1a73e8; color: white")]
    [InlineData("background: #0a0a50; color: white")]
    [InlineData("background: #888; color: black")]
    [InlineData("background: rgba(0, 0, 0, 0.1); color: #333")]
    [InlineData("background: linear-gradient(white, #ccc); color: #333")]
    public void TextStaysReadable(string style)
    {
        const float ReadableContrast = 4.5f;
        var original = Render($"<div style='{style}'>a</div>", false);
        var steps = Render($"<div style='{style}'>a</div>");
        var expected = MathF.Min(ReadableContrast, FindContrast(original));
        Assert.True(FindContrast(steps) >= expected * 0.99f, $"The contrast is {FindContrast(steps)} and not {expected}.");
    }

    // The hue tells what a color means.
    [Theory]
    [InlineData(0xFFFF0000)]
    [InlineData(0xFF008000)]
    [InlineData(0xFF0000FF)]
    public void ColorStaysSimilar(uint color)
    {
        const uint OpaqueAlpha = 0xFF000000;
        var text = FindTexts(Render($"<div style='color: #{color - OpaqueAlpha:x6}'>a</div>"))[0].Channels;
        var largest = MathF.Max(text.X, MathF.Max(text.Y, text.Z));
        var original = Parse(color).Channels;
        Assert.Equal(original.X == 0, text.X < largest);
        Assert.Equal(original.Y == 0, text.Y < largest);
        Assert.Equal(original.Z == 0, text.Z < largest);
    }

    [Fact]
    public void DarkPartsStay()
    {
        var steps = Render("<div style='background: #112233; color: #ddeeff; border-top: 2px solid #aabbcc'>a</div>");
        Assert.Contains(Parse(0xFF112233), FindFills(steps));
        Assert.Contains(Parse(0xFFAABBCC), FindFills(steps));
        Assert.Equal(Parse(0xFFDDEEFF), FindTexts(steps)[0]);
    }

    // Many messages contain a preview text for the list of messages in the color of the background.
    [Fact]
    public void HiddenTextStaysHidden()
    {
        var steps = Render("<div style='color: white'>a</div>");
        Assert.Equal(DarkBackground, FindTexts(steps)[0]);
    }

    // Dark lines become light, but a light line remains hard to see.
    [Fact]
    public void LinesFollowBackground()
    {
        var steps = Render("<div style='border-top: 1px solid black'></div><div style='border-top: 1px solid #eee'></div>");
        var fills = FindFills(steps);
        Assert.Equal(LightText, fills[1]);
        Assert.InRange(DarkColors.FindContrast(fills[2], DarkBackground), 1.01f, 1.5f);
    }

    // A bullet is an area as well, but a very small one.
    [Fact]
    public void BulletHasColorOfText()
    {
        Assert.Equal(LightText, FindFills(Render("<ul><li>a</li></ul>"))[^1]);
    }

    [Fact]
    public void ShadowStaysDark()
    {
        var steps = Render("<div style='box-shadow: 0 2px 4px black'></div>");
        Assert.Contains(steps, step => step is FillStep { Blur: > 0, Fill: SolidFill { Color: var color } } && color == PaintColor.Black);
    }

    // The text relies on the image, and the image stays the same.
    [Theory]
    [InlineData("white", true)]
    [InlineData("none", false)]
    public void TextOnImageKeepsColor(string fill, bool isUnchanged)
    {
        var address = CreateAddress($"<rect width='40' height='40' fill='{fill}'/>");
        var steps = Render($"<div style='background: url({address})'>a</div>");
        var expected = isUnchanged
            ? PaintColor.Black
            : LightText;
        Assert.Equal(expected, FindTexts(steps)[0]);
    }

    // A dark logo would disappear on the dark page. A light one already is on a dark area.
    [Theory]
    [InlineData("white", "<circle cx='20' cy='20' r='10'/>", true)]
    [InlineData("white", "<circle cx='20' cy='20' r='10' fill='orange'/>", false)]
    [InlineData("white", "<rect width='40' height='40'/>", false)]
    [InlineData("#112233", "<circle cx='20' cy='20' r='10'/>", false)]
    public void DarkLogoGetsLightBackground(string background, string shapes, bool hasBackground)
    {
        var steps = Render($"<div style='background: {background}'><img src=\"{CreateAddress(shapes)}\"></div>");
        var index = steps.FindIndex(static step => step is ImageStep);
        Assert.Equal(hasBackground, steps[index - 1] is FillStep { Fill: SolidFill { Color: var color } } && color == PaintColor.White);
    }

    // The colors of a mask only decide what is visible.
    [Fact]
    public void MasksStay()
    {
        const string Style = "background: red; mask: linear-gradient(white, transparent) luminance";
        var gradients = Render($"<div style='{Style}'></div>")
            .OfType<FillStep>()
            .Select(static step => step.Fill)
            .OfType<GradientFill>()
            .ToList();
        Assert.Equal(PaintColor.White.Channels, Assert.Single(gradients).Stops[0].Color.Channels);
    }

    [Theory]
    [InlineData("<meta name='color-scheme' content='light dark'>")]
    [InlineData("<style>:root { color-scheme: dark }</style>")]
    [InlineData("<style>@media (prefers-color-scheme: dark) { body { background: #000033 } }</style>")]
    public void OwnDarkDesignIsBetter(string head)
    {
        var steps = Render(head + "<div style='background: #ffffee'>a</div>");
        Assert.Contains(Parse(0xFFFFFFEE), FindFills(steps));
    }

    // Transformations and cut off parts must not lead to a wrong background.
    [Theory]
    [InlineData("<div style='background: #112233; width: 100px; transform: translate(300px, 80px)'></div><div style='position: relative; margin: 40px 0 0 300px; color: #333'>a</div>", 0xFF333333)]
    [InlineData("<div style='overflow: hidden; width: 20px'><div style='background: #112233; width: 400px'></div></div><div style='margin: -40px 0 0 200px; color: black'>a</div>", 0xFFE0E0E0)]
    public void BackgroundIsThatOfTheScreen(string markup, uint expected)
    {
        Assert.Equal(Parse(expected), FindTexts(Render(markup))[0]);
    }

    private static List<PaintStep> Render(string markup, bool isRecolored = true)
    {
        var document = new HtmlParser(new HtmlParserOptions()).ParseDocument(Reset + markup, TestContext.Current.CancellationToken).Document;
        var environment = new StyleEnvironment(new MediaEnvironment(isDark: isRecolored), fonts: PageRenderer.CreateMeasurer());
        using var renderer = new PageRenderer(document, environment);
        renderer.DarkPalette = isRecolored
            ? new DarkPalette(DarkBackground, LightText)
            : null;
        var size = new PhysicalSize(LayoutUnit.FromPixels(800), LayoutUnit.FromPixels(600));
        return [.. renderer.Render(size, size, TestContext.Current.CancellationToken).DisplayList.Steps];
    }

    private static List<PaintColor> FindFills(List<PaintStep> steps)
    {
        return [.. steps.OfType<FillStep>().Select(static step => step.Fill).OfType<SolidFill>().Select(static fill => fill.Color)];
    }

    private static List<PaintColor> FindTexts(List<PaintStep> steps)
    {
        return [.. steps.OfType<GlyphStep>().Select(static step => ((SolidFill)step.Fill).Color)];
    }

    // The contrast between the only text and what is behind it
    private static float FindContrast(List<PaintStep> steps)
    {
        var background = PaintColor.White;
        foreach (var step in steps)
        {
            switch (step)
            {
                case FillStep { Fill: SolidFill { Color: var color } }:
                    background = DarkColors.Mix(color, background);
                    break;
                case FillStep { Fill: GradientFill gradient }:
                    var sum = gradient.Stops.Aggregate(Vector3.Zero, static (sum, stop) => sum + stop.Color.Channels);
                    background = new PaintColor(sum / gradient.Stops.Length, 1);
                    break;
                default:
                    break;
            }
        }

        return DarkColors.FindContrast(FindTexts(steps)[0], background);
    }

    private static PaintColor Parse(uint color)
    {
        return PaintColor.Create(CssColor.CreateFromBytes(color));
    }

    private static string CreateAddress(string shapes)
    {
        var file = $"<svg xmlns='http://www.w3.org/2000/svg' width='40' height='40'>{shapes}</svg>";
        return "data:image/svg+xml;base64," + Convert.ToBase64String(Encoding.UTF8.GetBytes(file));
    }
}
