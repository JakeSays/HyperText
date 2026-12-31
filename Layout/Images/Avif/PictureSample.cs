using System;
using System.Collections.Immutable;

namespace HyperText.Layout.Images.Avif;

// The coded data of a single picture
internal sealed class PictureSample
{
    // The places of the data in the file, in their order
    public ImmutableArray<Range> Data { get; }

    // Whether the decoder can start with this picture. All others only contain the difference to
    // earlier ones.
    public bool IsKeyFrame { get; }

    public PictureSample(ImmutableArray<Range> data, bool isKeyFrame)
    {
        Data = data;
        IsKeyFrame = isKeyFrame;
    }
}
