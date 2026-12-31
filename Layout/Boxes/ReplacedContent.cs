using System.Numerics;
using HyperText.Layout.Geometry;
using HyperText.Layout.Images;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Boxes;

// The natural size of an image. A drawing can lack one or both sizes, and still have a ratio.
internal sealed class ReplacedContent
{
    // An image that the host has not loaded yet
    public static readonly ReplacedContent Missing = new(0, 0);

    // An image that does not exist, or that the user has blocked
    public static readonly ReplacedContent Unavailable = new(0, 0);

    // An image that the host has not downloaded, although it could
    public static readonly ReplacedContent Postponed = CreatePostponed(0, 0);

    // An image that fills the place that it gets, because its file does not define any size
    public static readonly ReplacedContent Undefined = new(null, null, 0, 0);

    private readonly float? _ratioWidth;
    private readonly float? _ratioHeight;

    // The two images of a mixture, which can depend on the box in different ways, and how much the
    // second one counts
    private readonly ReplacedContent? _firstPart;
    private readonly ReplacedContent? _secondPart;
    private readonly float _secondWeight;

    public float? Width { get; }

    public float? Height { get; }

    // The object that the painter draws
    public ContentImage? Image { get; }

    // Whether a placeholder fills the box until the host downloads the image.
    public bool IsPostponed { get; }

    public bool HasRatio => _ratioWidth is > 0 && _ratioHeight is > 0;

    // Whether nothing is known about the size.
    public bool IsUndefined => Width is null && Height is null && !HasRatio;

    public ReplacedContent(float? width, float? height, float? ratioWidth = null, float? ratioHeight = null, ContentImage? image = null)
    {
        Width = width;
        Height = height;
        _ratioWidth = ratioWidth ?? width;
        _ratioHeight = ratioHeight ?? height;
        Image = image;
    }

    private ReplacedContent(ContentImage? image, ReplacedContent first, ReplacedContent second, float secondWeight)
        : this(Mix(first.Width, second.Width, secondWeight), Mix(first.Height, second.Height, secondWeight), null, null, image)
    {
        _firstPart = first;
        _secondPart = second;
        _secondWeight = secondWeight;
    }

    private ReplacedContent(float width, float height, bool isPostponed)
        : this(width, height)
    {
        IsPostponed = isPostponed;
    }

    // An image whose file is missing. The size comes from the markup, and is zero if that does not
    // define it.
    public static ReplacedContent CreatePostponed(float width, float height)
    {
        return new ReplacedContent(width, height, true);
    }

    // The size of a mixture of two images is between those of both.
    public static ReplacedContent Mix(ReplacedContent first, ReplacedContent second, float secondWeight, ContentImage? image)
    {
        return new ReplacedContent(image, first, second, secondWeight);
    }

    public PhysicalSize? FindRatio()
    {
        return HasRatio
            ? AspectRatio.Approximate(_ratioWidth!.Value, _ratioHeight!.Value)
            : null;
    }

    public bool HasSameSize(ReplacedContent other)
    {
        return Width == other.Width && Height == other.Height && _ratioWidth == other._ratioWidth && _ratioHeight == other._ratioHeight;
    }

    // The same image with another size. The ratio does not change.
    public ReplacedContent Scale(float factor, ContentImage? image = null)
    {
        if (_firstPart is not null && _secondPart is not null)
        {
            return Mix(_firstPart.Scale(factor), _secondPart.Scale(factor), _secondWeight, image ?? Image);
        }

        return new ReplacedContent(Width * factor, Height * factor, _ratioWidth, _ratioHeight, image ?? Image);
    }

    // The size of the image if nothing else defines it. A missing length follows from the ratio, or
    // else it is that of the box.
    public Vector2 FindSize(Vector2 box)
    {
        if (_firstPart is not null && _secondPart is not null)
        {
            return Vector2.Lerp(_firstPart.FindSize(box), _secondPart.FindSize(box), _secondWeight);
        }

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

    private static float? Mix(float? first, float? second, float secondWeight)
    {
        return first is null && second is null
            ? null
            : float.Lerp(first ?? 0, second ?? 0, secondWeight);
    }
}
