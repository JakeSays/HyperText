using System;
using System.Numerics;
using HyperText.Dom.Geometry;
using HyperText.Dom.Svg;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Svg;

// Fits the coordinates of an image into its area.
internal static class SvgViewBoxes
{
    // Whether the image is not visible, because its coordinates do not have any extent.
    public static bool IsEmpty(DomRectangle? viewBox)
    {
        return viewBox is { } box && (box.Width <= 0 || box.Height <= 0);
    }

    // From the coordinates in the image to those of the area, which starts at zero. The size is
    // that of the area.
    public static Matrix3x2 FindTransform(DomRectangle? viewBox, SvgAspectRatio aspectRatio, Vector2 size)
    {
        if (viewBox is not { } box || IsEmpty(viewBox) || size.X <= 0 || size.Y <= 0)
        {
            return Matrix3x2.Identity;
        }

        var scaleX = size.X / box.Width;
        var scaleY = size.Y / box.Height;
        if (aspectRatio.Alignment is SvgAlignment.None)
        {
            return new Matrix3x2((float)scaleX, 0, 0, (float)scaleY, (float)(-box.X * scaleX), (float)(-box.Y * scaleY));
        }

        var scale = aspectRatio.Scaling is SvgScaling.Cover
            ? Math.Max(scaleX, scaleY)
            : Math.Min(scaleX, scaleY);
        var position = GetPosition(aspectRatio.Alignment);
        var x = ((size.X - (box.Width * scale)) * position.X) - (box.X * scale);
        var y = ((size.Y - (box.Height * scale)) * position.Y) - (box.Y * scale);
        return new Matrix3x2((float)scale, 0, 0, (float)scale, (float)x, (float)y);
    }

    // Fits an image that consists of pixels. Either it does not fill its area completely, or a part
    // of it is cut off.
    public static void FitImage(SvgAspectRatio aspectRatio, ref PaintRect source, ref PaintRect destination)
    {
        if (aspectRatio.Alignment is SvgAlignment.None)
        {
            return;
        }

        var scales = destination.Size / source.Size;
        var position = GetPosition(aspectRatio.Alignment);
        if (aspectRatio.Scaling is SvgScaling.Cover)
        {
            var size = destination.Size / float.Max(scales.X, scales.Y);
            var offset = (source.Size - size) * position;
            source = PaintRect.FromSize(offset.X, offset.Y, size.X, size.Y);
        }
        else
        {
            var size = source.Size * float.Min(scales.X, scales.Y);
            var offset = destination.TopLeft + ((destination.Size - size) * position);
            destination = PaintRect.FromSize(offset.X, offset.Y, size.X, size.Y);
        }
    }

    // How much of the free space is at the left and at the top: nothing, a half, or everything
    public static Vector2 GetPosition(SvgAlignment alignment)
    {
        const float Half = 0.5f;
        return alignment switch
        {
            SvgAlignment.None => new Vector2(0, 0),
            SvgAlignment.TopLeft => new Vector2(0, 0),
            SvgAlignment.Top => new Vector2(Half, 0),
            SvgAlignment.TopRight => new Vector2(1, 0),
            SvgAlignment.Left => new Vector2(0, Half),
            SvgAlignment.Center => new Vector2(Half, Half),
            SvgAlignment.Right => new Vector2(1, Half),
            SvgAlignment.BottomLeft => new Vector2(0, 1),
            SvgAlignment.Bottom => new Vector2(Half, 1),
            SvgAlignment.BottomRight => new Vector2(1, 1),
            _ => throw new ArgumentOutOfRangeException(nameof(alignment), alignment, "The alignment is not defined."),
        };
    }
}
