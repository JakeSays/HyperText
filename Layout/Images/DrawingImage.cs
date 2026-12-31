using System;
using System.Threading;
using HyperText.Dom.Svg;
using HyperText.Layout.Boxes;
using HyperText.Layout.Pages;
using HyperText.Layout.Svg;
using HyperText.Parsing;

namespace HyperText.Layout.Images;

// An SVG file that a page displays as an image, or a part of such a file. The styles are necessary
// for its size.
internal sealed class DrawingImage : SizedImage
{
    private readonly SvgRootElement _root;
    private readonly MeasuredPage _page;
    private readonly ReplacedContent _naturalSize;

    // The boxes for a page that uses single elements of the file
    private LayoutTree? _tree;

    public override bool IsFrame { get; }

    public override bool HasPixels => false;

    // The same part for an "object" or "embed"
    public override DrawingImage Frame => IsFrame
        ? this
        : new DrawingImage(Uri, File, _root, _page, _naturalSize, true);

    private DrawingImage(string uri, ReadOnlyMemory<byte> file, SvgRootElement root, MeasuredPage page, ReplacedContent naturalSize, bool isFrame)
        : base(uri, file)
    {
        _root = root;
        _page = page;
        _naturalSize = naturalSize;
        IsFrame = isFrame;
    }

    // The result is null if the file is not valid. The URI of the document only matters if other
    // files are relative to it. The images and fonts in the file have to be a part of it, because a
    // file never loads others.
    public static DrawingImage? Create(string uri, ReadOnlyMemory<byte> file, PageSettings settings, string? documentUri, CancellationToken cancellationToken)
    {
        if (SvgFileReader.Read(XmlDecoder.Decode(file.Span, null).Text, settings.Limits.SvgFiles, documentUri) is not { } root)
        {
            return null;
        }

        var page = new MeasuredPage(root.Document, CreateSettings(settings));
        page.Images.IsBlocking = true;
        page.DocumentFonts.IsBlocking = true;
        return new DrawingImage(uri, file, root, page, SvgFileReader.FindNaturalSize(page.Styles, root, null, cancellationToken), false);
    }

    public override ReplacedContent CreateContent(float density)
    {
        return _naturalSize.Scale(1 / density, this);
    }

    public override ContentImage FindPart(string fragment)
    {
        if (fragment.Length == 0)
        {
            return this;
        }

        // A text that does not select anything stands for the whole file.
        var naturalSize = SvgView.Find(_root, fragment) is { } part
            ? SvgFileReader.FindNaturalSize(_page.Styles, _root, part, CancellationToken.None)
            : _naturalSize;
        return new DrawingImage($"{Uri}#{fragment}", File, _root, _page, naturalSize, false);
    }

    // The styles and boxes of the file, for a page that uses single elements of it
    public LayoutTree FindTree(CancellationToken cancellationToken)
    {
        return _tree ??= _page.CreateTree(cancellationToken);
    }

    // As in Chrome, neither the size nor the zoom of the page has an influence on the media queries
    // of the file.
    private static PageSettings CreateSettings(PageSettings settings)
    {
        return settings.WithEnvironment(settings.Environment.WithMedia(new(), 1), settings.DefaultFontFamily);
    }
}
