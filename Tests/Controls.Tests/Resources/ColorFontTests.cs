using System;
using System.IO;
using SkiaSharp;
using Std.Html.Controls.Messages;
using Std.Html.Controls.Resources;
using Xunit;

namespace Std.Html.Controls.Tests.Resources;

public sealed class ColorFontTests
{
    private const int Size = 50;

    // A character of the test font that changes from red on the left to blue on the right
    private const string Gradient = "\U000F0100";

    [Fact]
    public void GlyphFillsSquare()
    {
        const int Top = Size / 5;
        var font = ColorFont.Load(ReadFile("gradients.ttf"))!;
        using var bitmap = CreateBitmap();
        Assert.True(font.Draw(Gradient, Size, bitmap.GetPixels(), bitmap.RowBytes));
        var left = bitmap.GetPixel(Size / 10, Top);
        var right = bitmap.GetPixel(Size * 8 / 10, Top);
        Assert.InRange(left.Red, 240, 255);
        Assert.InRange(left.Blue, 0, 15);
        Assert.InRange(right.Red, 0, 80);
        Assert.InRange(right.Blue, 175, 255);
        Assert.Equal(byte.MaxValue, right.Alpha);
        Assert.Equal(0, bitmap.GetPixel(Size / 2, Size - 1).Alpha);
    }

    // The application can then use another font.
    [Theory]
    [InlineData("a")]
    [InlineData(Gradient + Gradient)]
    [InlineData("")]
    public void OtherTextsAreMissing(string text)
    {
        var font = ColorFont.Load(ReadFile("gradients.ttf"))!;
        using var bitmap = CreateBitmap();
        Assert.False(font.Draw(text, Size, bitmap.GetPixels(), bitmap.RowBytes));
        Assert.Equal(SKColors.Yellow, bitmap.GetPixel(Size / 2, Size / 2));
    }

    [Fact]
    public void OtherFilesAreNoColorFonts()
    {
        var file = ReadFile("gradients.ttf");
        Assert.NotNull(ColorFont.Load(file, new MessageLimits(maximumFontSize: 30_000)));
        Assert.Null(ColorFont.Load(file, new MessageLimits(maximumFontSize: 10_000)));
        Assert.Null(ColorFont.Load(file.AsMemory(0, file.Length / 2)));
        Assert.Null(ColorFont.Load(ReadFile("mark-a.ttf")));
        Assert.Null(ColorFont.Load(new byte[10]));
    }

    [Fact]
    public void SizesAreChecked()
    {
        var font = ColorFont.Load(ReadFile("gradients.ttf"))!;
        Assert.Throws<ArgumentOutOfRangeException>(() => font.Draw(Gradient, 0, 1, Size));
        Assert.Throws<ArgumentOutOfRangeException>(() => font.Draw(Gradient, Size, 1, Size));
    }

    private static SKBitmap CreateBitmap()
    {
        var bitmap = new SKBitmap(Size, Size, SKColorType.Bgra8888, SKAlphaType.Premul);
        bitmap.Erase(SKColors.Yellow);
        return bitmap;
    }

    private static byte[] ReadFile(string name)
    {
        return File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestData", name));
    }
}
