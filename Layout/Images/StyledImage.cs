using System;
using System.Drawing;
using System.Numerics;
using HyperText.Css.Colors;
using HyperText.Css.Values;
using HyperText.Layout.Boxes;
using HyperText.Layout.Gradients;
using HyperText.Style;

namespace HyperText.Layout.Images;

// An image from a style that is never drawn: a loaded file, a gradient, a single color, or a
// mixture of two others.
internal sealed class StyledImage : ContentImage
{
    private readonly ComputedStyle _style;
    private readonly CssGradientValue? _gradient;

    // The opacity of a single color
    private readonly float _opacity;

    private readonly StyledImage? _first;
    private readonly StyledImage? _second;

    // How much the second image of a mixture counts, from 0 to 1
    private readonly float _amount;

    // Whether the image consists of one color.
    public bool IsColor => File is null && _gradient is null && _first is null;

    // Whether the image contains a file, and does not only consist of gradients and colors.
    public bool HasFile => File is not null || _first is { HasFile: true } || _second is { HasFile: true };

    // The file, or null for everything else
    public SizedImage? File { get; }

    // The size in pixels of the screen. Only files have one.
    public ReplacedContent NaturalSize { get; }

    private StyledImage(ComputedStyle style, SizedImage file, ReplacedContent naturalSize)
    {
        _style = style;
        File = file;
        NaturalSize = naturalSize;
    }

    private StyledImage(ComputedStyle style, CssGradientValue gradient)
    {
        _style = style;
        _gradient = gradient;
        NaturalSize = ReplacedContent.Undefined;
    }

    private StyledImage(ComputedStyle style, float opacity)
    {
        _style = style;
        _opacity = opacity;
        NaturalSize = ReplacedContent.Undefined;
    }

    private StyledImage(ComputedStyle style, StyledImage first, StyledImage second, float amount, float resolution)
    {
        _style = style;
        _first = first;
        _second = second;
        _amount = amount;
        NaturalSize = StyleImageRules.FindMixedSize(first.NaturalSize, first.IsColor, second.NaturalSize, second.IsColor, amount, this).Scale(1 / resolution, this);
    }

    // Returns null if the image is missing, or if the host has not delivered it yet.
    public static StyledImage? Find(CssValue value, ComputedStyle style, SizedImageStore images)
    {
        return Find(value, style, images, 1);
    }

    // A box fills every size with it.
    public override ReplacedContent CreateContent(float density)
    {
        return ReplacedContent.Undefined.Scale(1, this);
    }

    // The opacity of each pixel, from 0 to 1, if the image has this size. The result is null if the
    // host does not supply the pixels of a file.
    public Func<int, int, float>? FindOpacity(Size size, LayoutEngineHost? host)
    {
        if (File is not null)
        {
            return host?.DecodeSafely(File.Uri, File.File, size) is { } pixels
                ? (x, y) => pixels[((long)y * size.Width) + x] / (float)byte.MaxValue
                : null;
        }

        if (_gradient is not null)
        {
            const float HalfPixel = 0.5f;
            var gradient = GradientFactory.Create(_gradient, _style, new Vector2(size.Width, size.Height));
            return (x, y) => gradient.FindOpacity(new Vector2(x + HalfPixel, y + HalfPixel));
        }

        if (_first is null || _second is null)
        {
            return (_, _) => _opacity;
        }

        return _first.FindOpacity(size, host) is { } first && _second.FindOpacity(size, host) is { } second
            ? (x, y) => float.Lerp(first(x, y), second(x, y), _amount)
            : null;
    }

    private static StyledImage? Find(CssValue value, ComputedStyle style, SizedImageStore images, float resolution)
    {
        switch (value)
        {
            case CssGradientValue gradient:
                return new StyledImage(style, gradient);
            case CssColorImageValue color:
                return new StyledImage(style, (CssColorComputer.FindColor(color.Color, style.TextColor) ?? style.TextColor).Alpha);
            case CssUrlValue url:
                if (images.FindImage(url.Uri, style) is not { Image: SizedImage file } content)
                {
                    return null;
                }

                // A drawing does not have pixels, so the resolution does not matter.
                var usedResolution = file.HasPixels
                    ? resolution
                    : 1;
                return new StyledImage(style, file, content.Scale(style.EffectiveZoom / usedResolution));
            case CssImageSetValue set:
                return StyleImageRules.FindBestChoice(set, style, images.Formats) is { } choice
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
    private static StyledImage? Mix(CssCrossFadeValue mixture, ComputedStyle style, SizedImageStore images, float resolution)
    {
        if (mixture.First is CssKeywordValue || mixture.Second is CssKeywordValue)
        {
            return new StyledImage(style, 0);
        }

        return Find(mixture.First, style, images) is { } first && Find(mixture.Second, style, images) is { } second
            ? new StyledImage(style, first, second, StyleImageRules.FindAmount(mixture), resolution)
            : null;
    }
}
