using System.Collections.Generic;
using Std.Html.Css;
using Std.Html.Css.Conditions;
using Std.Html.Dom;
using Std.Html.Dom.Elements;
using Std.Html.Dom.Forms;
using Std.Html.Dom.Svg;
using Std.Html.Style.Environment;

namespace Std.Html.Style.Images;

// Chooses the address of an image from the attributes "src", "srcset" and "sizes", and from the "source" elements of a
// "picture". The choice is that of Chromium: the smallest image that has enough pixels for the screen.
internal sealed class ImageSourceSelector
{
    private readonly StyleEnvironment _environment;
    private readonly CssParserContext _context;
    private readonly MediaEvaluator _evaluator;

    // How many pixels of the screen a CSS pixel has
    public float PixelRatio => _environment.Media.PixelRatio;

    public ImageSourceSelector(StyleEnvironment environment, CssParserContext context)
    {
        _environment = environment;
        _context = context;
        _evaluator = new MediaEvaluator(environment);
    }

    // The address of an image or of a button with an image. The result is null if the element does not have an address at all.
    public ImageCandidate? FindSource(Element element)
    {
        return element switch
        {
            ImageElement image => FindImageSource(image),
            InputElement { FieldKind: FieldKind.Image } input => input.GetAttribute(HtmlAttribute.Src) is { } address
                ? new ImageCandidate(address)
                : null,
            SvgImageElement { Href: var address } => new ImageCandidate(address),
            SvgFilterImageElement { Href: var address } => new ImageCandidate(address),
            _ => null,
        };
    }

    private ImageCandidate? FindImageSource(ImageElement image)
    {
        if (FindPictureSource(image) is { } source)
        {
            return source;
        }

        var address = image.GetAttribute(HtmlAttribute.Src);
        if (image.GetAttribute(HtmlAttribute.Srcset) is not { } sourceSet)
        {
            return address is null
                ? null
                : new ImageCandidate(address);
        }

        var usualSource = string.IsNullOrEmpty(address)
            ? null
            : new ImageCandidate(address);
        return FindBest(SourceSetParser.Parse(sourceSet), image.GetAttribute(HtmlAttribute.Sizes), usualSource);
    }

    // The first "source" before the image that applies
    private ImageCandidate? FindPictureSource(ImageElement image)
    {
        if (image.Parent is not PictureElement picture)
        {
            return null;
        }

        foreach (var child in picture.Children)
        {
            if (child == image)
            {
                return null;
            }

            if (child is SourceElement source
                && source.GetAttribute(HtmlAttribute.Srcset) is { Length: > 0 } sourceSet
                && IsSupportedType(source.GetAttribute(HtmlAttribute.Type))
                && MatchesMedia(source)
                && FindBest(SourceSetParser.Parse(sourceSet), source.GetAttribute(HtmlAttribute.Sizes), null) is { } best)
            {
                return best;
            }
        }

        return null;
    }

    private bool MatchesMedia(SourceElement source)
    {
        return source.GetAttribute(HtmlAttribute.Media) is not { } media || _evaluator.Matches(CssMediaQueryList.Parse(media, _context));
    }

    // Skia decodes all of these formats. An empty type is also fine.
    private static bool IsSupportedType(string? type)
    {
        if (type is null)
        {
            return true;
        }

        var separator = type.IndexOf(';');
        var name = separator < 0
            ? type
            : type[..separator];
        return name.Trim().ToLowerInvariant() is
            "" or
            "image/jpeg" or
            "image/pjpeg" or
            "image/jpg" or
            "image/png" or
            "image/x-png" or
            "image/apng" or
            "image/gif" or
            "image/webp" or
            "image/avif" or
            "image/bmp" or
            "image/x-icon" or
            "image/vnd.microsoft.icon" or
            "image/svg+xml";
    }

    private ImageCandidate? FindBest(List<ImageCandidate> candidates, string? sizes, ImageCandidate? usualSource)
    {
        // The attribute "src" does not have a width, so it does not take part in a choice by width.
        var hasWidths = candidates.Exists(candidate => candidate.Width is not null);
        if (usualSource is not null && !hasWidths)
        {
            candidates.Add(usualSource);
        }

        if (candidates.Count == 0)
        {
            return null;
        }

        var displayWidth = hasWidths
            ? SourceSizes.FindWidth(sizes, _environment, _context)
            : 0;
        ImageCandidate? best = null;
        foreach (var candidate in candidates)
        {
            var fittingCandidate = candidate.Fit(displayWidth);
            if (best is null || IsBetter(fittingCandidate.Density, best.Density))
            {
                best = fittingCandidate;
            }
        }

        return best;
    }

    // Images with too few pixels are only used if there is no other one.
    private bool IsBetter(float density, float bestDensity)
    {
        var necessaryDensity = _environment.Media.PixelRatio;
        return bestDensity < necessaryDensity
            ? density > bestDensity
            : density >= necessaryDensity && density < bestDensity;
    }
}
