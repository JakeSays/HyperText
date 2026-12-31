using System;
using System.Collections.Immutable;
using System.Threading;
using HyperText.Layout.Images;
using SkiaSharp;

namespace HyperText.Painting.Images;

// Reads the frames of an animated image. Most of them only contain the difference to an earlier
// frame, so reading them in their order is much faster than any other one.
internal abstract class FrameDecoder
{
    // The user can restart an animation while another thread still reads a frame.
    private readonly Lock _lock = new();

    // How long each frame is visible
    public ImmutableArray<TimeSpan> Durations { get; }

    // How often the file should play, or null if it never ends.
    public int? LoopCount { get; }

    // Where the first row and the first column of the pixels in the file belong. The decoded frames
    // already are upright.
    public PixelOrigin Origin { get; }

    protected FrameDecoder(TimeSpan[] durations, int? loopCount, PixelOrigin origin)
    {
        Durations = [.. Array.ConvertAll(durations, AdaptDuration)];
        LoopCount = loopCount;
        Origin = origin;
    }

    // The result is null if the frame is damaged.
    public SKImage? Decode(int index)
    {
        lock (_lock)
        {
            return DecodeFrame(index);
        }
    }

    protected abstract SKImage? DecodeFrame(int index);

    // Some files contain very short times, to flash as fast as possible. Like all browsers, we make
    // them slower.
    private static TimeSpan AdaptDuration(TimeSpan duration)
    {
        const int ShortestDuration = 10;
        const int UsualDuration = 100;
        return duration.TotalMilliseconds <= ShortestDuration
            ? TimeSpan.FromMilliseconds(UsualDuration)
            : duration;
    }
}
