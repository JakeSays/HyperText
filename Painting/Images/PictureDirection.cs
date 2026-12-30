using System;
using System.Numerics;
using SkiaSharp;

namespace HyperText.Painting.Images;

// How the pixels in a file have to be turned or mirrored. A camera stores in the file how the user held it.
internal static class PictureDirection
{
    // Whether the width of the pixels in the file is the height of the picture.
    public static bool SwapsSides(SKEncodedOrigin origin)
    {
        return origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
    }

    // Leads from the pixels in the file to the picture. The size is that in the file.
    public static Matrix3x2 GetMatrix(SKEncodedOrigin origin, float width, float height)
    {
        return origin switch
        {
            SKEncodedOrigin.TopLeft => Matrix3x2.Identity,
            SKEncodedOrigin.TopRight => new Matrix3x2(-1, 0, 0, 1, width, 0),
            SKEncodedOrigin.BottomRight => new Matrix3x2(-1, 0, 0, -1, width, height),
            SKEncodedOrigin.BottomLeft => new Matrix3x2(1, 0, 0, -1, 0, height),
            SKEncodedOrigin.LeftTop => new Matrix3x2(0, 1, 1, 0, 0, 0),
            SKEncodedOrigin.RightTop => new Matrix3x2(0, 1, -1, 0, height, 0),
            SKEncodedOrigin.RightBottom => new Matrix3x2(0, -1, -1, 0, height, width),
            SKEncodedOrigin.LeftBottom => new Matrix3x2(0, -1, 1, 0, 0, width),
            _ => throw new ArgumentOutOfRangeException(nameof(origin), origin, "The direction is not defined."),
        };
    }
}
