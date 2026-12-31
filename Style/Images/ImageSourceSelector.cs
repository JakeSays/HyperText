using System;
using System.Collections.Generic;
using HyperText.Css;
using HyperText.Css.Conditions;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using HyperText.Dom.Svg;
using HyperText.Dom.Uris;
using HyperText.Style.Environment;

namespace HyperText.Style.Images;

// Chooses the URI of an image from the attributes "src", "srcset" and "sizes", and from the
// "source" elements of a "picture". The choice is that of Chromium: the smallest image that has
// enough pixels for the screen.
internal sealed class ImageSourceSelector
{
    private const string Automatic = "auto";
    private const string Lazy = "lazy";

    private readonly StyleEnvironment _environment;
    private readonly CssParserContext _context;
    private readonly MediaEvaluator _evaluator;
    private readonly ImageFormats _formats;

    // How many pixels of the screen a CSS pixel has
    public float PixelRatio => _environment.Media.PixelRatio;

    public ImageSourceSelector(StyleEnvironment environment, CssParserContext context, ImageFormats formats)
    {
        _environment = environment;
        _context = context;
        _formats = formats;
        _evaluator = new MediaEvaluator(environment);
    }

    // Whether the layout decides about the file of an image. The loading of such an image starts
    // after the layout, as the author allows this with the attribute "loading".
    public bool NeedsLayoutWidth(Element element)
    {
        if (element is not ImageElement image || !AllowsAutomaticSize(image))
        {
            return false;
        }

        var source = FindPictureSource(image);
        var sourceSet = (source ?? (Element)image).GetAttribute(HtmlAttribute.Srcset);
        return IsAutomatic(FindSizes(image, source))
            && sourceSet is not null
            && SourceSetParser.Parse(sourceSet).Exists(static candidate => candidate.Width is not null);
    }

    // The URI of an image, of a button with an image, of a picture in an "object" or "embed", or of
    // the poster for a video. The result is null if the element does not have such a URI at all.
    // The width is that of the image in the layout, in CSS pixels, or null if it is not known.
    public ImageCandidate? FindSource(Element element, float? layoutWidth = null)
    {
        return element switch
        {
            ImageElement image => FindImageSource(image, layoutWidth),
            InputElement { FieldKind: FieldKind.Image } input => input.GetAttribute(HtmlAttribute.Src) is { } uri
                ? new ImageCandidate(uri)
                : null,
            ObjectElement when string.IsNullOrEmpty(element.GetAttribute(HtmlAttribute.Classid)) => FindFile(element, HtmlAttribute.Data),
            EmbedElement => FindFile(element, HtmlAttribute.Src),
            VideoElement => element.GetAttribute(HtmlAttribute.Poster) is { Length: > 0 } uri
                ? new ImageCandidate(uri)
                : null,
            SvgImageElement { Href: var uri } => new ImageCandidate(uri),
            SvgFilterImageElement { Href: var uri } => new ImageCandidate(uri),
            _ => null,
        };
    }

    // The first "source" before the image that applies, or null if the image is not in a "picture"
    // or uses its own attributes
    public SourceElement? FindPictureSource(ImageElement image)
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
                && _formats.Supports(source.GetAttribute(HtmlAttribute.Type))
                && MatchesMedia(source)
                && SourceSetParser.Parse(sourceSet).Count > 0)
            {
                return source;
            }
        }

        return null;
    }

    // The file of an element that could also display something else than a picture, such as another
    // page. As in Chrome, the type comes from the attribute or from the end of the URI, because the
    // file is not there yet.
    private ImageCandidate? FindFile(Element element, HtmlAttribute attribute)
    {
        var uri = element.GetAttribute(attribute) ?? "";
        var type = element.GetAttribute(HtmlAttribute.Type);
        if (string.IsNullOrEmpty(type))
        {
            type = FileTypes.FindUriType(element.Document.ResolveUri(uri)?.Href ?? uri);
        }

        return type.Length > 0 && _formats.Supports(type)
            ? new ImageCandidate(uri)
            : null;
    }

    private static bool AllowsAutomaticSize(ImageElement image)
    {
        return Lazy.Equals(image.GetAttribute(HtmlAttribute.Loading), StringComparison.OrdinalIgnoreCase)
            && IsAutomatic(image.GetAttribute(HtmlAttribute.Sizes));
    }

    private static bool IsAutomatic(string? sizes)
    {
        return sizes is not null
            && (sizes.Equals(Automatic, StringComparison.OrdinalIgnoreCase) || sizes.StartsWith(Automatic + ",", StringComparison.OrdinalIgnoreCase));
    }

    // If the image has an automatic size, the attribute can be missing for the element "source".
    private static string? FindSizes(ImageElement image, SourceElement? source)
    {
        if (source is null)
        {
            return image.GetAttribute(HtmlAttribute.Sizes);
        }

        var usualSizes = AllowsAutomaticSize(image)
            ? Automatic
            : null;
        return source.GetAttribute(HtmlAttribute.Sizes) ?? usualSizes;
    }

    private ImageCandidate? FindImageSource(ImageElement image, float? layoutWidth)
    {
        var usedWidth = AllowsAutomaticSize(image)
            ? layoutWidth
            : null;
        if (FindPictureSource(image) is { } source)
        {
            return FindBest(SourceSetParser.Parse(source.GetAttribute(HtmlAttribute.Srcset)!), FindSizes(image, source), usedWidth, null);
        }

        var uri = image.GetAttribute(HtmlAttribute.Src);
        if (image.GetAttribute(HtmlAttribute.Srcset) is not { } sourceSet)
        {
            return uri is null
                ? null
                : new ImageCandidate(uri);
        }

        var usualSource = string.IsNullOrEmpty(uri)
            ? null
            : new ImageCandidate(uri);
        return FindBest(SourceSetParser.Parse(sourceSet), FindSizes(image, null), usedWidth, usualSource);
    }

    private bool MatchesMedia(SourceElement source)
    {
        return source.GetAttribute(HtmlAttribute.Media) is not { } media || _evaluator.Matches(CssMediaQueryList.Parse(media, _context));
    }

    private ImageCandidate? FindBest(List<ImageCandidate> candidates, string? sizes, float? layoutWidth, ImageCandidate? usualSource)
    {
        // The attribute "src" does not have a width, so it does not count in a choice by width.
        var hasWidths = candidates.Exists(static candidate => candidate.Width is not null);
        if (usualSource is not null && !hasWidths)
        {
            candidates.Add(usualSource);
        }

        if (candidates.Count == 0)
        {
            return null;
        }

        var displayWidth = hasWidths
            ? SourceSizes.FindWidth(sizes, _environment, _context, layoutWidth)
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

    // Images with too few pixels are only used if all images are like this.
    private bool IsBetter(float density, float bestDensity)
    {
        var necessaryDensity = _environment.Media.PixelRatio;
        return bestDensity < necessaryDensity
            ? density > bestDensity
            : density >= necessaryDensity && density < bestDensity;
    }
}
