using System.Numerics;
using HyperText.Css.Colors;
using HyperText.Css.Values;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Gradients;
using HyperText.Layout.Images;
using HyperText.Layout.Styles;
using HyperText.Painting.Display;
using HyperText.Painting.Images;
using HyperText.Style;

namespace HyperText.Painting.Backgrounds;

// An image from a style: a loaded file, a gradient, a single color, or a mixture of two others.
internal sealed class StyleImage
{
    private readonly CssGradientValue? _gradient;
    private readonly PaintColor? _color;

    // Whether the image consists of one color.
    public bool IsColor => _color is not null;

    // Whether the image contains a file, and does not only consist of gradients and colors.
    public bool HasFile => File is not null and not MixedImageFile { HasFile: false };

    // The file, or null for a color or a gradient
    public ImageFile? File { get; }

    // The size in device pixels. Only files have one.
    public ReplacedContent NaturalSize { get; }

    private StyleImage(ImageFile file, ReplacedContent naturalSize)
    {
        File = file;
        NaturalSize = naturalSize;
    }

    private StyleImage(CssGradientValue gradient)
    {
        _gradient = gradient;
        NaturalSize = ReplacedContent.Undefined;
    }

    private StyleImage(PaintColor color)
    {
        _color = color;
        NaturalSize = ReplacedContent.Undefined;
    }

    // Returns null if the image is missing, or if the host has not delivered it yet.
    public static StyleImage? Find(CssValue value, ComputedStyle style, ImageProvider images)
    {
        return Find(value, style, images, 1);
    }

    // The colors for an area of the given size, if this is not a file.
    public PaintFill CreateFill(ComputedStyle style, Vector2 size)
    {
        return _gradient is null
            ? new SolidFill(_color ?? default)
            : GradientFills.Create(GradientFactory.Create(_gradient, style, size));
    }

    // Draws the whole image into an area.
    public void Draw(DisplayListBuilder list, ComputedStyle style, PaintRect area)
    {
        if (File is null)
        {
            list.Fill(area, CreateFill(style, area.Size), area.TopLeft);
        }
        else if (File.GetImage(area.Size, style.EffectiveZoom, style.IsDark) is { } image)
        {
            var isPixelated = style.HasSharpPixels;
            list.Add(new ImageStep(image, PaintRect.FromSize(0, 0, image.Width, image.Height), area, isPixelated));
        }
    }

    private static StyleImage? Find(CssValue value, ComputedStyle style, ImageProvider images, float resolution)
    {
        switch (value)
        {
            case CssGradientValue gradient:
                return new StyleImage(gradient);
            case CssColorImageValue color:
                var imageColor = CssColorComputer.FindColor(color.Color, style.TextColor) ?? style.TextColor;
                return new StyleImage(PaintColor.Create(imageColor));
            case CssUrlValue url:
                if (images.FindImage(url.Uri, style) is not { Image: ImageFile file } content)
                {
                    return null;
                }

                // A drawing does not have pixels, so the resolution does not matter.
                var usedResolution = file is BitmapFile
                    ? resolution
                    : 1;
                return new StyleImage(file, content.Scale(style.EffectiveZoom / usedResolution));
            case CssImageSetValue set:
                return StyleImageRules.FindBestChoice(set, style, ImageDecoder.Formats) is { } choice
                    ? Find(choice.Image, style, images, StyleImageRules.FindResolution(choice))
                    : null;
            case CssCrossFadeValue mixture:
                return Mix(mixture, style, images, resolution);
            default:
                return null;
        }
    }

    // Both images have to be there. If one of them is "none", nothing is visible, but the image
    // still exists.
    private static StyleImage? Mix(CssCrossFadeValue mixture, ComputedStyle style, ImageProvider images, float resolution)
    {
        if (mixture.First is CssKeywordValue || mixture.Second is CssKeywordValue)
        {
            return new StyleImage(default(PaintColor));
        }

        if (Find(mixture.First, style, images) is not { } first || Find(mixture.Second, style, images) is not { } second)
        {
            return null;
        }

        var limits = (images as ImageStore)?.FileSettings.Limits ?? RenderingLimits.Default;
        var file = new MixedImageFile(first, second, StyleImageRules.FindAmount(mixture), style, limits);
        return new StyleImage(file, file.CreateContent(resolution));
    }
}
