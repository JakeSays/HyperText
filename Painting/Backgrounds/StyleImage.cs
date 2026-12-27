using System.Numerics;
using Std.Html.Css.Colors;
using Std.Html.Css.Syntax;
using Std.Html.Css.Values;
using Std.Html.Layout.Boxes;
using Std.Html.Painting.Display;
using Std.Html.Painting.Images;
using Std.Html.Style;

namespace Std.Html.Painting.Backgrounds;

// An image from a style: a loaded file, a gradient, or a single color.
internal sealed class StyleImage
{
    private readonly CssGradientValue? _gradient;
    private readonly PaintColor? _color;

    // The file, or null for everything that the style itself describes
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

    // Returns null if there is no image, or if the host has not delivered it yet.
    public static StyleImage? Find(CssValue value, ComputedStyle style, ImageProvider images)
    {
        return Find(value, style, images, 1);
    }

    // The colors for an area of the given size, if this is not a file.
    public PaintFill CreateFill(ComputedStyle style, Vector2 size)
    {
        return _gradient is null
            ? new SolidFill(_color ?? default)
            : GradientFactory.Create(_gradient, style, size);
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
                return images.FindImage(url.Address) is { Image: ImageFile file } content
                    ? new StyleImage(file, content.Scale(style.EffectiveZoom / resolution))
                    : null;
            case CssImageSetValue set:
                return FindBestChoice(set, style) is { } choice
                    ? Find(choice.Image, style, images, FindResolution(choice))
                    : null;
            default:
                return null;
        }
    }

    // The first image with enough pixels for the screen, or else the one with the most pixels
    private static CssImageChoice? FindBestChoice(CssImageSetValue set, ComputedStyle style)
    {
        CssImageChoice? best = null;
        foreach (var choice in set.Choices)
        {
            var resolution = FindResolution(choice);
            var isBetter = best is not { } current
                || (FindResolution(current) < style.EffectiveZoom
                    ? resolution > FindResolution(current)
                    : resolution >= style.EffectiveZoom && resolution < FindResolution(current));
            if (isBetter)
            {
                best = choice;
            }
        }

        return best;
    }

    private static float FindResolution(CssImageChoice choice)
    {
        var resolution = choice.Resolution switch
        {
            CssNumericValue number => number.Number * CssUnits.GetCanonicalFactor(number.Unit),
            CssMathValue calculation => calculation.FindKnownNumber() ?? 1,
            _ => 1,
        };
        return resolution > 0
            ? (float)resolution
            : 1;
    }
}
