using System;
using System.IO;
using SkiaSharp;
using Std.Html.Controls.Messages;
using Std.Html.Controls.Resources;
using Xunit;

namespace Std.Html.Controls.Tests.Resources;

public sealed class ImageConverterTests
{
    [Fact]
    public void AvifBecomesPng()
    {
        var file = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestData", "animation.avif"));
        var result = ImageConverter.ConvertToPng(file);
        Assert.NotNull(result);
        using var data = SKData.CreateCopy(result);
        using var codec = SKCodec.Create(data);
        using var bitmap = SKBitmap.Decode(codec);
        Assert.Equal(SKEncodedImageFormat.Png, codec.EncodedFormat);

        // The first picture of the animation is red.
        var color = bitmap.GetPixel(bitmap.Width / 2, bitmap.Height / 2);
        Assert.InRange(color.Red, 240, 255);
        Assert.InRange(color.Green, 0, 15);
        Assert.InRange(color.Blue, 0, 15);
    }

    [Fact]
    public void DamagedAndLargeImagesAreMissing()
    {
        using var bitmap = new SKBitmap(20, 10);
        bitmap.Erase(SKColors.Blue);
        using var data = bitmap.Encode(SKEncodedImageFormat.Webp, 100);
        Assert.NotNull(ImageConverter.ConvertToPng(data.AsSpan(), new MessageLimits(maximumImagePixelCount: 200)));
        Assert.Null(ImageConverter.ConvertToPng(data.AsSpan(), new MessageLimits(maximumImagePixelCount: 199)));
        Assert.Null(ImageConverter.ConvertToPng("no image"u8));
    }
}
