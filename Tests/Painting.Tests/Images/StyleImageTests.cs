using System;
using System.IO;
using HyperText.Layout.Images;
using HyperText.Painting.Images;
using HyperText.Painting.Tests.Boxes;
using SkiaSharp;
using Xunit;

namespace HyperText.Painting.Tests.Images;

// Images from style sheets, and the properties that choose a part or the direction of an image. A
// square of the page has 10 pixels.
public sealed class StyleImageTests
{
    // A red and a blue half beside each other, each with a width of 20 pixels and a height of 10
    private const string Halves =
        "data:image/svg+xml,%3Csvg xmlns=%22http://www.w3.org/2000/svg%22 width=%2240%22 height=%2210%22%3E"
        + "%3Crect width=%2220%22 height=%2210%22 fill=%22red%22/%3E%3Crect x=%2220%22 width=%2220%22 height=%2210%22 fill=%22blue%22/%3E%3C/svg%3E";

    [Theory]
    [InlineData("linear-gradient(red, red)", "rrrr--")]
    [InlineData("image(blue)", "bbbb--")]
    [InlineData("image-set(linear-gradient(red, red) 1x)", "rrrr--")]
    [InlineData("image-set(linear-gradient(red, red) 0x)", "------")]
    [InlineData("-webkit-cross-fade(linear-gradient(red, red), linear-gradient(blue, blue), 0.2)", "rrrr--")]
    [InlineData("-webkit-cross-fade(linear-gradient(red, red), linear-gradient(blue, blue), 80%)", "bbbb--")]
    [InlineData("-webkit-cross-fade(linear-gradient(red, red), none, 0.2)", "------")]
    public void ImageFillsArea(string image, string expected)
    {
        using var background = new DrawnPage($"<div style='width: 40px; height: 10px; background: {image}'></div>");
        Assert.Equal(expected, background.DescribeRow(0, 6));

        using var content = new DrawnPage($"<div style='width: 40px; height: 10px; content: {image}'></div>");
        Assert.Equal(expected, content.DescribeRow(0, 6));
    }

    // As in Chrome, a gradient only fills generated content if it is not a part of another
    // function.
    [Theory]
    [InlineData("linear-gradient(red, red)", "rrrr--")]
    [InlineData("image(blue)", "bbbb--")]
    [InlineData("image-set(linear-gradient(red, red) 1x)", "------")]
    public void ImageFillsGeneratedContent(string image, string expected)
    {
        using var page = new DrawnPage(
            $"<style>div::before {{ content: {image}; display: block; width: 40px; height: 10px; font-size: 0 }}</style><div></div>");

        Assert.Equal(expected, page.DescribeRow(0, 6));
    }

    // The picture consists of a red and a blue pixel. The edge between them is only sharp with some
    // values.
    [Theory]
    [InlineData("auto", false)]
    [InlineData("pixelated", true)]
    [InlineData("crisp-edges", true)]
    public void LargePixelsCanHaveSharpEdges(string rendering, bool isSharp)
    {
        using var bitmap = new SKBitmap(new SKImageInfo(2, 1, SKColorType.Rgba8888, SKAlphaType.Premul));
        bitmap.SetPixel(0, 0, SKColors.Red);
        bitmap.SetPixel(1, 0, SKColors.Blue);
        using var file = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        var uri = $"data:image/png;base64,{Convert.ToBase64String(file.ToArray())}";
        using var page = new DrawnPage($"<img src='{uri}' style='display: block; width: 40px; height: 10px; image-rendering: {rendering}'>");

        Assert.Equal(isSharp, page.FindColor(19, 5) == "#ff0000");
    }

    // The style can replace the content of an element by an image.
    [Theory]
    [InlineData("<img src=x alt=y>")]
    [InlineData("<input type=image alt=y>")]
    [InlineData("<div>text</div>")]
    public void ImageReplacesContent(string element)
    {
        const string File = "data:image/svg+xml,"
            + "%3Csvg xmlns='http://www.w3.org/2000/svg' width='10' height='10'%3E%3Crect width='10' height='10' fill='red' /%3E%3C/svg%3E";
        using var page = new DrawnPage($"<style>img, input, div {{ content: url(\"{File}\"); display: block }}</style>{element}");
        Assert.Equal("r-", page.DescribeRow(0, 2));
    }

    // Percentages relate to the free space, which is negative for a large image. So the smaller one
    // of them is at the right side of the image.
    [Theory]
    [InlineData("0%", "rr")]
    [InlineData("min(0%, 100%)", "bb")]
    [InlineData("max(0%, 100%)", "rr")]
    [InlineData("calc(min(0%, 100%) + 0px)", "bb")]
    public void PercentagesOfNegativeSpaceAreComparedLater(string position, string expected)
    {
        using var page = new DrawnPage($"<div style=\"width: 20px; height: 10px; background: url('{Halves}'); background-position: {position} 0\"></div>");
        Assert.Equal(expected, page.DescribeRow(0, 2));
    }

    // Both images have the size of the result. That is between their own sizes.
    [Theory]
    [InlineData(0, "rrbb----")]
    [InlineData(1, "ggg-----")]
    public void MixtureHasSizeBetweenBoth(double amount, string expected)
    {
        const string Other = "data:image/svg+xml,%3Csvg xmlns=%22http://www.w3.org/2000/svg%22 width=%2230%22 height=%2210%22%3E%3Crect width=%2230%22 height=%2210%22 fill=%22lime%22/%3E%3C/svg%3E";
        using var page = new DrawnPage(
            $"<div style='width: 80px; height: 10px; background: -webkit-cross-fade(url(\"{Halves}\"), url(\"{Other}\"), {amount}) no-repeat'></div>");

        Assert.Equal(expected, page.DescribeRow(0, 8));
    }

    // The other parts of the image can still be visible if there is room for them in the box.
    [Theory]
    [InlineData("", "rrbb--")]
    [InlineData("object-view-box: inset(0 50% 0 0)", "rr----")]
    [InlineData("object-view-box: xywh(10px 0 20px 10px)", "rb----")]
    [InlineData("object-view-box: rect(0 60px 10px -10px)", "-rrbb--")]
    [InlineData("object-view-box: xywh(20px 0 20px 10px); width: 40px; height: 10px", "bbbb--")]
    [InlineData("object-view-box: xywh(20px 0 20px 10px); width: 40px; height: 10px; object-fit: contain", "rbb---")]
    [InlineData("object-view-box: inset(0 100% 0 0)", "rrbb--")]
    public void ViewBoxChoosesPart(string style, string expected)
    {
        using var page = new DrawnPage($"<img style='display: block; {style}' src='{Halves}'>");

        Assert.Equal(expected, page.DescribeRow(0, expected.Length));
    }

    // The width in the layout is 50 pixels, so the second file is large enough.
    [Fact]
    public void LayoutChoosesFile()
    {
        const string File = "data:image/svg+xml,%3Csvg%20xmlns=%22http://www.w3.org/2000/svg%22%3E%3Crect%20width=%22100%25%22%20height=%22100%25%22%20fill=%22{0}%22/%3E%3C/svg%3E";
        var sources = $"{File.Replace("{0}", "red", StringComparison.Ordinal)} 40w, {File.Replace("{0}", "lime", StringComparison.Ordinal)} 60w, "
            + $"{File.Replace("{0}", "blue", StringComparison.Ordinal)} 2000w";
        using var page = new DrawnPage($"<div style='width: 50px'><img loading=lazy sizes=auto style='display: block; width: 100%; height: 10px' srcset='{sources}'></div>");

        Assert.Equal("ggggg---", page.DescribeRow(0, 8));
    }

    // The file contains a red half on the left, and the note that the camera was upside down.
    [Theory]
    [InlineData("", false, "bbrr--")]
    [InlineData("image-orientation: none", false, "rrbb--")]
    [InlineData("image-orientation: from-image", false, "bbrr--")]
    [InlineData("", true, "bbrr--")]
    [InlineData("image-orientation: none", true, "rrbb--")]
    public void PageCanIgnoreDirection(string style, bool isBackground, string expected)
    {
        var uri = $"data:image/png;base64,{Convert.ToBase64String(CreateUpsideDownPicture())}";
        var markup = isBackground
            ? $"<div style='height: 10px; background: url({uri}) no-repeat; {style}'></div>"
            : $"<img style='display: block; {style}' src='{uri}'>";
        using var page = new DrawnPage(markup);

        Assert.Equal(expected, page.DescribeRow(0, 6));
    }

    private static byte[] CreateUpsideDownPicture()
    {
        const int Width = 40;
        const int Height = 10;
        const int HeaderSize = 33;
        using var bitmap = new SKBitmap(new SKImageInfo(Width, Height, SKColorType.Rgba8888, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(SKColors.Blue);
            using var paint = new SKPaint { Color = SKColors.Red };
            canvas.DrawRect(0, 0, Width / 2, Height, paint);
        }

        using var file = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        var bytes = file.ToArray();
        using var output = new MemoryStream();
        output.Write(bytes.AsSpan(0, HeaderSize));

        // A list with one entry: the tag 0x0112, a short number, one of them, and the direction
        var builder = new PngFileBuilder();
        builder.Add(PngChunkType.CameraData, [(byte)'M', (byte)'M', 0, 42, 0, 0, 0, 8, 0, 1, 1, 0x12, 0, 3, 0, 0, 0, 1, 0, 3, 0, 0, 0, 0, 0, 0]);
        output.Write(builder.Build().AsSpan(PngFormat.Signature.Length));
        output.Write(bytes.AsSpan(HeaderSize));
        return output.ToArray();
    }
}
