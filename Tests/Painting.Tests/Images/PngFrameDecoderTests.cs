using System.Linq;
using HyperText.Layout.Images;
using HyperText.Painting.Images;
using SkiaSharp;
using Xunit;

namespace HyperText.Painting.Tests.Images;

public sealed class PngFrameDecoderTests
{
    private const long MaximumPixelCount = 1000;

    private static readonly SKColor Red = new(0xFF, 0, 0);
    private static readonly SKColor Green = new(0, 0xFF, 0);
    private static readonly SKColor Blue = new(0, 0, 0xFF);

    private static readonly string[] Expected =
    [
        "rrrr rrrr rrrr",
        "ggrr ggrr rrrr",
        "rrrr rrbb rrbb",
        "rrrg rr.. rr..",
        "r..g r... rr..",
        "r..g r... rr..",
        "bbbb bbbb bbbb",
    ];

    [Fact]
    public void FramesDependOnEarlierOnes()
    {
        var decoder = Read(CreateFile())!;
        Assert.Equal(Expected, FrameText.DescribeAll(decoder));

        // The second loop starts with the first frame again.
        Assert.Equal(Expected, FrameText.DescribeAll(decoder));
    }

    [Theory]
    [InlineData(6)]
    [InlineData(3)]
    [InlineData(2)]
    public void AnyFrameCanBeTheFirst(int index)
    {
        var decoder = Read(CreateFile())!;
        Assert.Equal(Expected[index], FrameText.Describe(decoder, index));
        Assert.Equal(Expected[1], FrameText.Describe(decoder, 1));
    }

    // Some files have another picture for programs that do not know animations.
    [Fact]
    public void HiddenImageIsNoFrame()
    {
        var file = new AnimatedPngBuilder(2, 1, 2, 0).AddHiddenImage(Blue).Add(Red, 20).Add(Green, 20).Build();
        Assert.Equal(["rr", "gg"], FrameText.DescribeAll(Read(file)!));
        Assert.NotNull(ImageDecoder.Decode(file, MaximumPixelCount)?.Animation);
    }

    // A single frame replaces the hidden image, but there is nothing to play.
    [Fact]
    public void SingleFrameIsNoAnimation()
    {
        var hidden = new AnimatedPngBuilder(3, 1, 1, 0).AddHiddenImage(Blue).Add(Red, SKRectI.Create(1, 0, 1, 1), 0, true).Build();
        Assert.Equal([".r."], FrameText.DescribeAll(Read(hidden)!));
        var image = ImageDecoder.Decode(hidden, MaximumPixelCount);
        Assert.NotNull(image);
        Assert.Null(image.Animation);

        Assert.Null(Read(new AnimatedPngBuilder(2, 1, 1, 0).Add(Red, 20).Build()));
        Assert.Null(Read(new AnimatedPngBuilder(2, 1, 0, 0).AddHiddenImage(Blue).Build()));
    }

    [Fact]
    public void DurationsAreFractions()
    {
        var area = SKRectI.Create(1, 1);
        var file = new AnimatedPngBuilder(1, 1, 5, 0)
            .Add(Red, area, 1, 4, 0, false)
            .Add(Red, area, 3, 2, 0, false)
            .Add(Red, area, 5, 0, 0, false)
            .Add(Red, area, 1, 100, 0, false)
            .Add(Red, area, 0, 1, 0, false)
            .Build();
        Assert.Equal([250, 1500, 50, 100, 100], Read(file)!.Durations.Select(static duration => duration.TotalMilliseconds));
    }

    [Theory]
    [InlineData(0u, null)]
    [InlineData(1u, 1)]
    [InlineData(5u, 5)]
    [InlineData(uint.MaxValue, int.MaxValue)]
    public void FileDecidesAboutLoops(uint count, int? expected)
    {
        Assert.Equal(expected, Read(new AnimatedPngBuilder(1, 1, 2, count).Add(Red, 20).Add(Blue, 20).Build())!.LoopCount);
    }

    // The frames before the mistake still play.
    [Theory]
    [InlineData(2, 0, 4, 1, 0)]
    [InlineData(0, 2, 1, 2, 0)]
    [InlineData(0, 0, 0, 1, 0)]
    [InlineData(-1, 0, 1, 1, 0)]
    [InlineData(0, 0, 1, 1, 3)]
    public void MistakeEndsAnimation(int left, int top, int width, int height, byte disposal)
    {
        var area = new SKRectI(left, top, left + width, top + height);
        var file = new AnimatedPngBuilder(4, 3, 4, 0).Add(Red, 20).Add(Green, 20).Add(Blue, area, disposal, false).Add(Blue, 20).Build();
        Assert.Equal(["rrrr rrrr rrrr", "gggg gggg gggg"], FrameText.DescribeAll(Read(file)!));
    }

    [Fact]
    public void NumberOfFramesIsLimit()
    {
        var file = new AnimatedPngBuilder(1, 1, 2, 0).Add(Red, 20).Add(Green, 20).Add(Blue, 20).Build();
        Assert.Equal(["r", "g"], FrameText.DescribeAll(Read(file)!));
    }

    [Fact]
    public void UsualFileIsNoAnimation()
    {
        using var bitmap = new SKBitmap(2, 2);
        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        Assert.Null(Read(data.ToArray()));
        Assert.Null(Read([]));
        Assert.Null(Read([.. "acTL"u8]));
    }

    // Damaged files are common, and nothing in them may lead to an exception.
    [Fact]
    public void DamagedFileIsHarmless()
    {
        var file = CreateFile();
        for (var i = 0; i < file.Length; i++)
        {
            Play(file[..i]);
            foreach (var value in (byte[])[0, 1, 0x7F, byte.MaxValue])
            {
                var copy = file.ToArray();
                copy[i] = value;
                Play(copy);
            }
        }
    }

    private static byte[] CreateFile()
    {
        return new AnimatedPngBuilder(4, 3, 7, 0)
            .Add(Red, 20)
            .Add(Green, SKRectI.Create(0, 0, 2, 2), AnimatedPngBuilder.RestorePreviousFrame, false)
            .Add(Blue, SKRectI.Create(2, 1, 2, 2), AnimatedPngBuilder.ClearFrame, false)
            .Add(Green, SKRectI.Create(3, 0, 1, 1), AnimatedPngBuilder.KeepFrame, false)
            .Add(SKColors.Transparent, SKRectI.Create(1, 0, 2, 2), AnimatedPngBuilder.KeepFrame, true)
            .Add(SKColors.Transparent, SKRectI.Create(0, 0, 4, 3), AnimatedPngBuilder.KeepFrame, false)
            .Add(Blue, 20)
            .Build();
    }

    private static PngFrameDecoder? Read(byte[] file)
    {
        return PngAnimationReader.Read(file, PixelOrigin.TopLeft);
    }

    private static void Play(byte[] file)
    {
        // The limit also applies to a damaged file with an enormous size.
        ImageDecoder.Decode(file, MaximumPixelCount);
        using var data = SKData.CreateCopy(file);
        using var codec = SKCodec.Create(data);
        if (codec is null || (long)codec.Info.Width * codec.Info.Height > MaximumPixelCount || Read(file) is not { } decoder)
        {
            return;
        }

        for (var i = 0; i < decoder.Durations.Length; i++)
        {
            decoder.Decode(i)?.Dispose();
        }
    }
}
