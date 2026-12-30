using System.IO;
using System.Linq;
using HyperText.Painting.Images;
using SkiaSharp;
using Xunit;

namespace HyperText.Painting.Tests.Images;

public sealed class CodecFrameDecoderTests
{
    private const long MaximumPixelCount = 1000;

    // Each frame shows its own rectangle and what is left of the ones before.
    private static readonly string[] Expected =
    [
        "rrrr rrrr rrrr",
        "ggrr ggrr rrrr",
        "rrrr rrbb rrbb",
        "rrrg rr.. rr..",
        "bbbb bbbb bbbb",
    ];

    [Fact]
    public void FramesDependOnEarlierOnes()
    {
        var decoder = CreateDecoder();
        Assert.Equal(Expected, FrameText.DescribeAll(decoder));

        // The second loop starts with the first frame again.
        Assert.Equal(Expected, FrameText.DescribeAll(decoder));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(2)]
    [InlineData(1)]
    public void AnyFrameCanBeTheFirst(int index)
    {
        Assert.Equal(Expected[index], FrameText.Describe(CreateDecoder(), index));
    }

    [Fact]
    public void FlashingFramesBecomeSlower()
    {
        var file = new GifBuilder(1, 1, 0).Add(1, 0).Add(2, 10).Add(3, 20).Add(1, 1000).Build();
        Assert.Equal([100, 100, 20, 1000], CreateDecoder(file).Durations.Select(static duration => duration.TotalMilliseconds));
    }

    // Chrome plays a file with the number 1 twice.
    [Theory]
    [InlineData(null, 1)]
    [InlineData(0, null)]
    [InlineData(1, 2)]
    [InlineData(5, 6)]
    public void FileDecidesAboutLoops(int? repetitions, int? expected)
    {
        Assert.Equal(expected, CreateDecoder(new GifBuilder(1, 1, repetitions).Add(1, 20).Add(2, 20).Build()).LoopCount);
    }

    [Fact]
    public void SingleFrameIsNoAnimation()
    {
        var image = ImageDecoder.Decode(new GifBuilder(2, 2, 0).Add(1, 20).Build(), MaximumPixelCount);
        Assert.NotNull(image);
        Assert.Null(image.Animation);
        Assert.NotNull(ImageDecoder.Decode(new GifBuilder(2, 2, 0).Add(1, 20).Add(2, 20).Build(), MaximumPixelCount)?.Animation);
    }

    [Fact]
    public void LimitAppliesToAnimations()
    {
        Assert.Null(ImageDecoder.Decode(new GifBuilder(40, 40, 0).Add(1, 20).Add(2, 20).Build(), MaximumPixelCount));
    }

    // Damaged files are common, and nothing in them may lead to an exception.
    [Fact]
    public void IncompleteFileIsHarmless()
    {
        var file = CreateFile();
        for (var length = 0; length < file.Length; length++)
        {
            var part = file[..length];
            using var codec = SKCodec.Create(new MemoryStream(part));
            if (codec is not { FrameCount: > 0 })
            {
                continue;
            }

            var decoder = new CodecFrameDecoder(codec);
            for (var i = 0; i < decoder.Durations.Length; i++)
            {
                decoder.Decode(i)?.Dispose();
            }
        }
    }

    private static byte[] CreateFile()
    {
        return new GifBuilder(4, 3, 0)
            .Add(1, 20)
            .Add(2, 20, 0, 0, 2, 2, GifBuilder.RestorePreviousFrame)
            .Add(3, 20, 2, 1, 2, 2, GifBuilder.ClearFrame)
            .Add(2, 20, 3, 0, 1, 1, GifBuilder.KeepFrame)
            .Add(3, 20)
            .Build();
    }

    private static CodecFrameDecoder CreateDecoder()
    {
        return CreateDecoder(CreateFile());
    }

    private static CodecFrameDecoder CreateDecoder(byte[] file)
    {
        using var data = SKData.CreateCopy(file);
        return new CodecFrameDecoder(SKCodec.Create(data));
    }
}
