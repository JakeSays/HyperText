using System.Numerics;
using Std.Html.Layout.Geometry;

namespace Std.Html.Layout.Boxes;

// The natural size of an image. A drawing can lack one or both sizes, and still have a ratio.
internal sealed class ReplacedContent
{
    // An image that the host has not loaded yet
    public static readonly ReplacedContent Missing = new(0, 0);

    // An image that does not exist, or that the user does not want to load
    public static readonly ReplacedContent Unavailable = new(0, 0);

    // An image without any size of its own, which fills the place that it gets.
    public static readonly ReplacedContent Undefined = new(null, null, 0, 0);

    private readonly float? _ratioWidth;
    private readonly float? _ratioHeight;

    public float? Width { get; }

    public float? Height { get; }

    // The object that the painter draws
    public object? Image { get; }

    public bool HasRatio => _ratioWidth is > 0 && _ratioHeight is > 0;

    // Whether nothing is known about the size.
    public bool IsUndefined => Width is null && Height is null && !HasRatio;

    public ReplacedContent(float? width, float? height, float? ratioWidth = null, float? ratioHeight = null, object? image = null)
    {
        Width = width;
        Height = height;
        _ratioWidth = ratioWidth ?? width;
        _ratioHeight = ratioHeight ?? height;
        Image = image;
    }

    public PhysicalSize? FindRatio()
    {
        return HasRatio
            ? new PhysicalSize(LayoutUnit.FromPixels(_ratioWidth!.Value), LayoutUnit.FromPixels(_ratioHeight!.Value))
            : null;
    }

    // The same image with another size. The ratio does not change.
    public ReplacedContent Scale(float factor, object? image = null)
    {
        return new ReplacedContent(Width * factor, Height * factor, _ratioWidth, _ratioHeight, image ?? Image);
    }

    // The size of the image if nothing else defines it. A missing length follows from the ratio, or else it is that of the box.
    public Vector2 FindSize(Vector2 box)
    {
        if (Width is { } width)
        {
            var otherHeight = HasRatio
                ? GetHeight(width)
                : box.Y;
            return new Vector2(width, Height ?? otherHeight);
        }

        if (Height is { } height)
        {
            return HasRatio
                ? new Vector2(GetWidth(height), height)
                : new Vector2(box.X, height);
        }

        if (!HasRatio)
        {
            return box;
        }

        // The largest size that fits into the box
        var fittingWidth = GetWidth(box.Y);
        return fittingWidth <= box.X
            ? new Vector2(fittingWidth, box.Y)
            : new Vector2(box.X, GetHeight(box.X));
    }

    // The width for a height, if there is a ratio.
    public float GetWidth(float height)
    {
        return height * _ratioWidth!.Value / _ratioHeight!.Value;
    }

    public float GetHeight(float width)
    {
        return width * _ratioHeight!.Value / _ratioWidth!.Value;
    }
}
