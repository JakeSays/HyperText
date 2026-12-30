using System;
using System.Collections.Generic;
using SkiaSharp;

namespace HyperText.Painting.Images;

// One frame of an animated PNG file
internal sealed class PngFrame
{
    // The part of the image that the frame changes
    public SKRectI Area { get; }

    public TimeSpan Duration { get; }

    // What happens with the area before the next frame
    public SKCodecAnimationDisposalMethod Disposal { get; }

    // Whether transparent pixels also replace what is below them.
    public bool ReplacesPixels { get; }

    // The places of the compressed pixels in the file
    public List<Range> Data { get; } = [];

    public PngFrame(SKRectI area, TimeSpan duration, SKCodecAnimationDisposalMethod disposal, bool replacesPixels)
    {
        Area = area;
        Duration = duration;
        Disposal = disposal;
        ReplacesPixels = replacesPixels;
    }
}
