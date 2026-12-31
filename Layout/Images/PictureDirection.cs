using System;
using System.Numerics;

namespace HyperText.Layout.Images;

// How the pixels in a file have to be turned or mirrored. A camera stores in the file how the user
// held it.
internal static class PictureDirection
{
    // Whether the width of the pixels in the file is the height of the picture.
    public static bool SwapsSides(PixelOrigin origin)
    {
        return origin is PixelOrigin.LeftTop or PixelOrigin.RightTop or PixelOrigin.RightBottom or PixelOrigin.LeftBottom;
    }

    // Leads from the pixels in the file to the picture. The size is that in the file.
    public static Matrix3x2 GetMatrix(PixelOrigin origin, float width, float height)
    {
        return origin switch
        {
            PixelOrigin.TopLeft => Matrix3x2.Identity,
            PixelOrigin.TopRight => new Matrix3x2(-1, 0, 0, 1, width, 0),
            PixelOrigin.BottomRight => new Matrix3x2(-1, 0, 0, -1, width, height),
            PixelOrigin.BottomLeft => new Matrix3x2(1, 0, 0, -1, 0, height),
            PixelOrigin.LeftTop => new Matrix3x2(0, 1, 1, 0, 0, 0),
            PixelOrigin.RightTop => new Matrix3x2(0, 1, -1, 0, height, 0),
            PixelOrigin.RightBottom => new Matrix3x2(0, -1, -1, 0, height, width),
            PixelOrigin.LeftBottom => new Matrix3x2(0, -1, 1, 0, 0, width),
            _ => throw new ArgumentOutOfRangeException(nameof(origin), origin, "The direction is not defined."),
        };
    }
}
