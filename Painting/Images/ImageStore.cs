using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Layout.Images;
using HyperText.Layout.Svg;
using HyperText.Painting.Backgrounds;
using HyperText.Style;
using HyperText.Style.Images;

namespace HyperText.Painting.Images;

// The images of a document with their pixels.
internal sealed class ImageStore : DocumentImages
{
    private const string IconName = "BrokenImage.png";
    private const string LargeIconName = "BrokenImageLarge.png";
    private const string PlaceholderIconName = "ImagePlaceholder.svg";

    private static readonly Lazy<ImageFile?> Icon = new(() => LoadIcon(IconName));
    private static readonly Lazy<ImageFile?> LargeIcon = new(() => LoadIcon(LargeIconName));

    // The files that only this message has. A copy of its content needs them.
    private readonly Dictionary<string, ReadOnlyMemory<byte>> _files = new(StringComparer.Ordinal);

    // The host can add an image while another thread still creates the boxes.
    private readonly Lock _fileLock = new();

    // The fonts and colors for SVG files. The owner replaces them when those of the page change.
    public ImageFileSettings FileSettings { get; set; }

    // Whether the page needs the images for the mouse pointer. Most pages without a control are
    // never under the mouse.
    public bool LoadsCursors { get; set; }

    // This drawing belongs to the thread of the page, and is sharp in every size.
    public override ReplacedContent? PlaceholderIcon
    {
        get
        {
            field ??= SvgFile.Create(ReadResource(PlaceholderIconName), this)?.CreateContent(1);
            return field;
        }
    }

    public override ReplacedContent? MissingIcon
    {
        get
        {
            // The large icon has twice as many pixels for the same size.
            const float LargeRatio = 2;
            return Selector.PixelRatio >= LargeRatio
                ? LargeIcon.Value?.CreateContent(LargeRatio)
                : Icon.Value?.CreateContent(1);
        }
    }

    // An animated image is visible again. This happens on the thread that draws the page.
    public event Action? AnimationAppeared;

    // Whether animated images only consist of their first frame, for example on paper.
    public bool HasStillImages { get; set; }

    // Whether the style sheets of SVG files can move something. Otherwise, the files look as if
    // their animations were finished.
    public bool PlaysAnimations { get; set; }

    // How often an animation of these style sheets repeats at most, or null if they decide
    public int? MaximumIterationCount { get; set; }

    // The setting for "prefers-reduced-motion" in the style sheets of SVG files
    public bool HasReducedMotion { get; set; }

    public bool HasAnimations => GetAnimations().Length > 0;

    // The document only matters for "image-orientation".
    public ImageStore(ImageSourceSelector selector, ImageFileSettings fileSettings, Document? document = null)
        : base(selector, document)
    {
        FileSettings = fileSettings;
    }

    // Uses the images of another store that are there already.
    public void CopyImages(ImageStore other)
    {
        foreach (var (uri, image) in other.GetLoadedImages())
        {
            if (!IsKnown(uri))
            {
                SetImage(uri, CopyImage(image));
            }
        }
    }

    // Pixels never change, but an SVG file is a document that only belongs to one page.
    private ContentImage? CopyImage(ContentImage image)
    {
        return image switch
        {
            SvgFile drawing => drawing.CreateCopy(this),
            BitmapFile bitmap when HasStillImages => bitmap.WithoutAnimation(),
            _ => image,
        };
    }

    public override ReplacedContent? Add(string uri, ReadOnlyMemory<byte> file)
    {
        var content = base.Add(uri, file);
        if (content is not null && !IsRemote(uri))
        {
            lock (_fileLock)
            {
                _files[uri] = file;
            }
        }

        return content;
    }

    // The file of an image that is a part of the message, or null. An image from the internet does
    // not count, because its URI leads to it everywhere.
    public ReadOnlyMemory<byte>? FindFile(string uri)
    {
        lock (_fileLock)
        {
            if (_files.TryGetValue(RemoveFragment(uri), out var file))
            {
                return file;
            }
        }

        return null;
    }

    // The URI of an image with the same file, or null if there is none
    public string? FindUri(ReadOnlySpan<byte> file)
    {
        lock (_fileLock)
        {
            foreach (var (uri, other) in _files)
            {
                if (file.SequenceEqual(other.Span))
                {
                    return uri;
                }
            }
        }

        return null;
    }

    // The pixels of an image as a file, or null if they are not known. This is for programs that do
    // not understand HTML.
    public byte[]? EncodePixels(string uri)
    {
        return (FindLoadedImage(uri) as BitmapFile)?.Encode();
    }

    public ImageAnimation[] GetAnimations()
    {
        var animations = new List<ImageAnimation>();
        foreach (var (_, image) in GetLoadedImages())
        {
            if (image is ImageFile { Animation: { } animation })
            {
                animations.Add(animation);
            }
        }

        return [.. animations];
    }

    public void NotifyAnimationAppeared()
    {
        AnimationAppeared?.Invoke();
    }

    public override void RequestCursors(CssListValue cursors, ComputedStyle style)
    {
        if (!LoadsCursors)
        {
            return;
        }

        foreach (var value in cursors.Values)
        {
            if (value is CssCursorImageValue cursor)
            {
                CursorImage.Find(cursor, style, this);
            }
        }
    }

    protected override ContentImage? Read(ReadOnlyMemory<byte> file, bool? isSvg, string uri)
    {
        if (isSvg ?? SvgFileReader.IsCandidate(file.Span))
        {
            return SvgFile.Create(file.Span, this);
        }

        var image = ImageDecoder.Decode(file.Span, FileSettings.Limits.MaximumImagePixelCount);
        if (HasStillImages)
        {
            return image?.WithoutAnimation();
        }

        if (image?.Animation is { } animation)
        {
            animation.Appeared += NotifyAnimationAppeared;
        }

        return image;
    }

    protected override ReplacedContent? FindOtherImage(CssValue value, ComputedStyle style)
    {
        if (StyleImage.Find(value, style, this) is not { } image)
        {
            return null;
        }

        // The layout adds the zoom to the size itself. As in Chrome, an element with a gradient
        // does not get any size from it.
        var file = image.File ?? new StyledImageFile(image, style, FileSettings.Limits);
        return image.HasFile
            ? image.NaturalSize.Scale(1 / style.EffectiveZoom, file)
            : new ReplacedContent(0, 0, null, null, file);
    }

    protected override ContentImage? CreateDrawing(ContentImage image, string uri)
    {
        return (image as SvgFile)?.CreateCopy(this, uri);
    }

    protected override LayoutTree? FindTree(ContentImage drawing)
    {
        return ((SvgFile)drawing).GetTree();
    }

    private static ImageFile? LoadIcon(string name)
    {
        return ImageDecoder.Decode(ReadResource(name), RenderingLimits.DefaultMaximumPixelCount);
    }

    private static byte[] ReadResource(string name)
    {
        using var stream = typeof(ImageStore).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"The resource '{name}' is missing.");
        using var file = new MemoryStream();
        stream.CopyTo(file);
        return file.ToArray();
    }
}
