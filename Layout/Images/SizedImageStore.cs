using System;
using System.Runtime.CompilerServices;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Layout.Pages;
using HyperText.Layout.Svg;
using HyperText.Style;
using HyperText.Style.Images;

namespace HyperText.Layout.Images;

// The images of a document with their sizes. The application draws them itself.
internal sealed class SizedImageStore : DocumentImages
{
    private PageSettings _settings;

    public override ReplacedContent MissingIcon { get; } = IconImage.Broken.CreateContent(1);

    public override ReplacedContent PlaceholderIcon { get; } = IconImage.Placeholder.CreateContent(1);

    public ImageFormats Formats => _settings.Formats;

    public SizedImageStore(ImageSourceSelector selector, PageSettings settings, Document document)
        : base(selector, document)
    {
        _settings = settings;
    }

    // The size of an SVG file can depend on the settings, for example on the usual size of text.
    public void ChangeSettings(PageSettings settings)
    {
        _settings = settings;
        foreach (var (uri, image) in GetLoadedImages())
        {
            if (image is DrawingImage drawing)
            {
                SetImage(uri, ReadDrawing(drawing.File, uri));
            }
        }
    }

    protected override ContentImage? Read(ReadOnlyMemory<byte> file, bool? isSvg, string uri)
    {
        if (isSvg ?? SvgFileReader.IsCandidate(file.Span))
        {
            return ReadDrawing(file, uri);
        }

        if (ImageSizeReader.Read(file, _settings.Limits.MaximumImagePixelCount) is { } size)
        {
            return new PixelImage(uri, file, size);
        }

        return _settings.Host?.FindSizeSafely(uri, file) is { } otherSize && (long)otherSize.Width * otherSize.Height <= _settings.Limits.MaximumImagePixelCount
            ? new PixelImage(uri, file, PictureSize.CreateUpright(otherSize))
            : null;
    }

    // As in the painter, the size of a gradient does not count for an element.
    protected override ReplacedContent? FindOtherImage(CssValue value, ComputedStyle style)
    {
        if (StyledImage.Find(value, style, this) is not { } image)
        {
            return null;
        }

        var content = image.File ?? (ContentImage)image;
        return image.HasFile
            ? image.NaturalSize.Scale(1 / style.EffectiveZoom, content)
            : new ReplacedContent(0, 0, null, null, content);
    }

    protected override ContentImage? CreateDrawing(ContentImage image, string uri)
    {
        return image is DrawingImage drawing
            ? DrawingImage.Create(uri, drawing.File, _settings, uri, CancellationToken)
            : null;
    }

    protected override LayoutTree? FindTree(ContentImage drawing)
    {
        return ((DrawingImage)drawing).FindTree(CancellationToken);
    }

    // An image can contain others as data, so the depth is limited.
    private DrawingImage? ReadDrawing(ReadOnlyMemory<byte> file, string uri)
    {
        return RuntimeHelpers.TryEnsureSufficientExecutionStack()
            ? DrawingImage.Create(uri, file, _settings, null, CancellationToken)
            : null;
    }
}
