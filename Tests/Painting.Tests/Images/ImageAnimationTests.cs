using System;
using System.Diagnostics;
using System.Threading;
using HyperText.Painting.Images;
using SkiaSharp;
using Xunit;

namespace HyperText.Painting.Tests.Images;

public sealed class ImageAnimationTests
{
    private const int FrameTime = 50;

    private static readonly SKColor Red = new(0xFF, 0, 0);
    private static readonly SKColor Green = new(0, 0xFF, 0);
    private static readonly SKColor Blue = new(0, 0, 0xFF);

    private readonly FrameAnimation _animation = Create(0);
    private TimeSpan _now;

    [Fact]
    public void FramesFollowEachOther()
    {
        Start(_animation);
        foreach (var color in (SKColor[])[Red, Green, Blue, Red, Green, Blue, Red])
        {
            Assert.Equal(color, Draw(_animation));
            Continue(_animation);
        }
    }

    [Fact]
    public void FrameWaitsForItsTime()
    {
        Start(_animation);
        _now += TimeSpan.FromMilliseconds(FrameTime - 1);
        Assert.False(_animation.Update(_now, true, null));
        Assert.Equal(TimeSpan.FromMilliseconds(FrameTime), _animation.NextUpdate);
        Assert.Equal(Red, Draw(_animation));
    }

    // Nobody sees the image after scrolling, so the timer can stop until the image appears again.
    [Fact]
    public void InvisibleImageWaits()
    {
        var count = 0;
        _animation.Appeared += () => count++;
        Assert.False(_animation.Update(_now, true, null));
        Assert.Null(_animation.NextUpdate);
        Draw(_animation);
        Draw(_animation);
        Assert.Equal(1, count);

        _animation.Update(_now, true, null);
        Continue(_animation);
        _now += TimeSpan.FromMilliseconds(FrameTime);
        Assert.False(_animation.Update(_now, true, null));
        Assert.Null(_animation.NextUpdate);
        Assert.Equal(1, count);

        Assert.Equal(Green, Draw(_animation));
        Assert.Equal(2, count);
        _animation.Update(_now, true, null);
        Continue(_animation);
        Assert.Equal(Blue, Draw(_animation));
    }

    // The number of the host is more important than that of the file.
    [Theory]
    [InlineData(null, null, 1)]
    [InlineData(null, 2, 2)]
    [InlineData(3, null, 4)]
    [InlineData(3, 1, 1)]
    [InlineData(0, 2, 2)]
    public void AnimationStopsAtLastFrame(int? repetitions, int? loopCount, int expectedCount)
    {
        const int FrameCount = 3;
        var animation = Create(repetitions);
        Start(animation);
        for (var i = 0; i < (expectedCount * FrameCount) - 1; i++)
        {
            Continue(animation, loopCount);
            Draw(animation);
        }

        _now += TimeSpan.FromHours(1);
        Assert.False(animation.Update(_now, true, loopCount));
        Assert.Null(animation.NextUpdate);
        Assert.Equal(Blue, Draw(animation));

        // A click starts from the beginning.
        Assert.True(animation.Toggle(true, loopCount));
        Assert.Equal(Red, Draw(animation));
        animation.Update(_now, true, loopCount);
        Continue(animation, loopCount);
        Assert.Equal(Green, Draw(animation));
    }

    [Fact]
    public void ClickStopsAndContinues()
    {
        Start(_animation);
        Continue(_animation);
        Draw(_animation);
        Assert.False(_animation.Toggle(true, null));
        _now += TimeSpan.FromHours(1);
        Assert.False(_animation.Update(_now, true, null));
        Assert.Null(_animation.NextUpdate);
        Assert.Equal(Green, Draw(_animation));

        Assert.False(_animation.Toggle(true, null));
        Assert.False(_animation.Update(_now, true, null));
        Assert.Equal(_now + TimeSpan.FromMilliseconds(FrameTime), _animation.NextUpdate);
        Continue(_animation);
        Assert.Equal(Blue, Draw(_animation));
    }

    [Fact]
    public void WithoutAnimationsTheFirstFrameIsVisible()
    {
        Start(_animation);
        Continue(_animation);
        Draw(_animation);
        Assert.True(_animation.Update(_now, false, null));
        Assert.Equal(Red, Draw(_animation));
        Assert.False(_animation.Update(_now, false, null));
        Assert.Null(_animation.NextUpdate);

        // The user can still play a single image.
        _animation.Toggle(false, null);
        _animation.Update(_now, false, null);
        Continue(_animation, null, false);
        Assert.Equal(Green, Draw(_animation));
        _animation.ForgetUserChoice();
        Assert.True(_animation.Update(_now, false, null));
        Assert.Equal(Red, Draw(_animation));
    }

    private static FrameAnimation Create(int? repetitions)
    {
        const long MaximumPixelCount = 1000;
        var file = new GifBuilder(2, 2, repetitions).Add(1, FrameTime).Add(2, FrameTime).Add(3, FrameTime).Build();
        return ImageDecoder.Decode(file, MaximumPixelCount)!.Animation!;
    }

    private static SKColor Draw(FrameAnimation animation)
    {
        using var frame = animation.GetCurrentFrame();
        using var bitmap = SKBitmap.FromImage(frame.Pixels);
        return bitmap.GetPixel(0, 0);
    }

    // Draws the image for the first time.
    private void Start(FrameAnimation animation)
    {
        Draw(animation);
        Assert.False(animation.Update(_now, true, null));
        Assert.Equal(_now + TimeSpan.FromMilliseconds(FrameTime), animation.NextUpdate);
    }

    // Lets the time pass until the next frame. Another thread prepares it, which needs a moment.
    private void Continue(FrameAnimation animation, int? loopCount = null, bool playsAutomatically = true)
    {
        const int MaximumSeconds = 10;
        _now += TimeSpan.FromMilliseconds(FrameTime);
        var clock = Stopwatch.StartNew();
        while (!animation.Update(_now, playsAutomatically, loopCount))
        {
            Assert.NotNull(animation.NextUpdate);
            Assert.True(clock.Elapsed.TotalSeconds < MaximumSeconds);
            Thread.Sleep(1);
        }
    }
}
