using System;
using System.Drawing;
using System.Numerics;
using HyperText.Css.Values;
using HyperText.Layout.Geometry;
using HyperText.Painting.Display;
using HyperText.Painting.Skia;
using HyperText.Style;
using SkiaSharp;

namespace HyperText.Painting.Images;

// An image as the mouse pointer. As in browsers, the zoom of the page does not change its size.
internal sealed class CursorImage : IEquatable<CursorImage>
{
    // A larger image could hide a large part of the application.
    private const float MaximumLength = 128;

    // The size of a drawing whose file does not define one
    private const float DefaultLength = 32;

    private readonly ImageFile _file;
    private readonly RenderingLimits _limits;

    // Both are in CSS pixels.
    private readonly Vector2 _size;
    private readonly Vector2 _hotspot;

    // Whether a drawing uses its dark design.
    private readonly bool _isDark;

    private CursorImage(ImageFile file, Vector2 size, Vector2 hotspot, bool isDark, RenderingLimits limits)
    {
        _file = file;
        _size = size;
        _hotspot = Vector2.Clamp(hotspot, Vector2.Zero, Vector2.Max(size - Vector2.One, Vector2.Zero));
        _isDark = isDark;
        _limits = limits;
    }

    // Returns null if the image is missing, empty or too large.
    public static CursorImage? Find(CssCursorImageValue value, ComputedStyle style, ImageStore images)
    {
        // The property "image-orientation" does not count here, so a single file does not need the
        // style.
        var content = value.Image is CssUrlValue url
            ? images.FindImage(url.Uri)
            : images.FindImage(value.Image, style);
        if (content is not { Image: ImageFile file })
        {
            return null;
        }

        var size = content.FindSize(new Vector2(DefaultLength));
        var isValid = size is { X: > 0, Y: > 0 } && float.Ceiling(size.X) <= MaximumLength && float.Ceiling(size.Y) <= MaximumLength;
        return isValid
            ? new CursorImage(file, size, FindHotspot(value, file, size), style.IsDark, images.FileSettings.Limits)
            : null;
    }

    // The area that the image covers while the mouse is at a point, in CSS pixels before the zoom
    // of the page
    public RectangleF FindArea(Vector2 point)
    {
        return new RectangleF(new PointF(point - _hotspot), new SizeF(_size));
    }

    // The bytes of a PNG file. The scale is the number of its pixels for each CSS pixel.
    public byte[] CreatePng(float scale)
    {
        var area = new Rectangle(default, FindPixelSize(scale));
        var size = new Vector2(area.Width, area.Height);

        // A mouse pointer does not move by itself, so it only consists of the first frame.
        var file = _file is BitmapFile bitmap
            ? bitmap.WithoutAnimation()
            : _file;
        var list = new DisplayListBuilder(_limits);
        if (file.GetImage(size, scale, _isDark) is { } image)
        {
            var source = PaintRect.FromSize(0, 0, image.Width, image.Height);
            list.Add(new ImageStep(image, source, PaintRect.FromSize(0, 0, size.X, size.Y), false));
        }

        return PictureWriter.Encode(area, SKColors.Transparent, canvas => SkiaPainter.Draw(canvas, list.Build()));
    }

    // The pixel of this file that points at something
    public Point FindHotspot(float scale)
    {
        var size = FindPixelSize(scale);
        return new Point(FindPixel(_hotspot.X, size.Width), FindPixel(_hotspot.Y, size.Height));

        int FindPixel(float place, int length)
        {
            return Math.Min((int)MathF.Round(place * scale, MidpointRounding.AwayFromZero), length - 1);
        }
    }

    public bool Equals(CursorImage? other)
    {
        return other is not null
            && _file == other._file
            && _size == other._size
            && _hotspot == other._hotspot
            && _isDark == other._isDark;
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as CursorImage);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(_file, _size, _hotspot, _isDark);
    }

    // The place from the style, or else that from the file, whose own pixels can be smaller than
    // CSS pixels.
    private static Vector2 FindHotspot(CssCursorImageValue value, ImageFile file, Vector2 size)
    {
        if (value is { HotspotX: { } left, HotspotY: { } top })
        {
            return new Vector2(left, top);
        }

        if (file is not BitmapFile { Hotspot: { } hotspot } bitmap)
        {
            return Vector2.Zero;
        }

        var pixelSize = bitmap.CreateContent(1).FindSize(size);
        return hotspot.X < pixelSize.X && hotspot.Y < pixelSize.Y
            ? hotspot * size / pixelSize
            : Vector2.Zero;
    }

    private Size FindPixelSize(float scale)
    {
        return new Size(FindPixelLength(_size.X), FindPixelLength(_size.Y));

        int FindPixelLength(float length)
        {
            return Math.Max((int)MathF.Round(length * scale, MidpointRounding.AwayFromZero), 1);
        }
    }
}
