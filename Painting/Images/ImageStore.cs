using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Std.Html.Css;
using Std.Html.Css.Values;
using Std.Html.Dom;
using Std.Html.Dom.Addresses;
using Std.Html.Dom.Elements;
using Std.Html.Layout.Boxes;
using Std.Html.Painting.Backgrounds;
using Std.Html.Painting.Pages;
using Std.Html.Style;
using Std.Html.Style.Images;

namespace Std.Html.Painting.Images;

// The images of a document. The store never loads anything: it lists the addresses that are missing, and the host adds them.
internal sealed class ImageStore : ImageProvider
{
    private const string IconName = "BrokenImage.png";
    private const string LargeIconName = "BrokenImageLarge.png";
    private const string PlaceholderIconName = "ImagePlaceholder.svg";

    // Everything after this only selects a part of a file.
    private const char FragmentMark = '#';

    private static readonly Lazy<ImageFile?> Icon = new(() => LoadIcon(IconName));
    private static readonly Lazy<ImageFile?> LargeIcon = new(() => LoadIcon(LargeIconName));

    private readonly Document? _document;

    // The host can add an image while another thread still creates the boxes.
    private readonly Lock _lock = new();

    // An image is null if the host does not deliver it.
    private readonly Dictionary<string, ImageFile?> _images = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ImageRequest> _requests = new(StringComparer.Ordinal);

    // The images that the host loads at the moment
    private readonly HashSet<string> _pendingAddresses = new(StringComparer.Ordinal);

    // The images that the host has not downloaded. The page only requests them again after a call of "ForgetFailures".
    private readonly HashSet<string> _postponedAddresses = new(StringComparer.Ordinal);

    // The images with a placeholder, which stays visible during the download.
    private readonly HashSet<string> _placeholderAddresses = new(StringComparer.Ordinal);

    // The SVG files whose elements the page uses
    private readonly Dictionary<string, SvgFile> _drawings = new(StringComparer.Ordinal);

    // The files that only this message has. A copy of its content needs them.
    private readonly Dictionary<string, ReadOnlyMemory<byte>> _files = new(StringComparer.Ordinal);

    // The widths in the layout for images whose file depends on it, in CSS pixels
    private readonly Dictionary<Element, float> _layoutWidths = [];

    // Chooses between the images for different screens. The owner replaces it when the size of the window changes.
    public ImageSourceSelector Selector { get; set; }

    // The fonts and colors for SVG files. The owner replaces them when those of the page change.
    public ImageFileSettings FileSettings { get; set; }

    // Stops the layout of the SVG files together with that of the page.
    public CancellationToken CancellationToken { get; set; }

    // Whether an image that the host has not added yet counts as missing. Otherwise its place stays empty until it arrives.
    public bool IsBlocking { get; set; }

    // Whether an image that is not downloaded has a placeholder. Otherwise it looks the same as a missing one.
    public bool HasPlaceholders { get; set; }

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

    // Whether the style sheets of SVG files can move something. Otherwise, the files look as if their animations were finished.
    public bool PlaysAnimations { get; set; }

    // How often an animation of these style sheets repeats at most, or null if they decide
    public int? MaximumIterationCount { get; set; }

    // The setting for "prefers-reduced-motion" in the style sheets of SVG files
    public bool HasReducedMotion { get; set; }

    public bool HasAnimations => GetAnimations().Length > 0;

    // The document only matters for "image-orientation".
    public ImageStore(ImageSourceSelector selector, ImageFileSettings fileSettings, Document? document = null)
    {
        Selector = selector;
        FileSettings = fileSettings;
        _document = document;
    }

    // Uses the images of another store that are there already.
    public void CopyImages(ImageStore other)
    {
        var images = new List<KeyValuePair<string, ImageFile?>>();
        lock (other._lock)
        {
            images.AddRange(other._images);
        }

        lock (_lock)
        {
            foreach (var (address, image) in images)
            {
                if (image is not null && !_images.ContainsKey(address))
                {
                    _images.Add(address, CopyImage(image));
                    _requests.Remove(address);
                }
            }
        }
    }

    // Pixels never change, but an SVG file is a document that only belongs to one page.
    private ImageFile? CopyImage(ImageFile image)
    {
        return image switch
        {
            SvgFile drawing => drawing.CreateCopy(this),
            BitmapFile bitmap when HasStillImages => bitmap.WithoutAnimation(),
            _ => image,
        };
    }

    // Adds a file that the host has loaded. The address has to be that of the request. The result is null if the file does not contain an
    // image that we can display.
    public ReplacedContent? Add(string address, ReadOnlyMemory<byte> file)
    {
        var image = Decode(file.Span, SvgFile.IsCandidate(file.Span));
        SetImage(address, image);
        if (image is not null && !IsRemote(address))
        {
            lock (_lock)
            {
                _files[address] = file;
            }
        }

        return image?.CreateContent(1);
    }

    // The file of an image that is a part of the message, or null. An image from the internet does not count, because its address leads to
    // it everywhere.
    public ReadOnlyMemory<byte>? FindFile(string address)
    {
        lock (_lock)
        {
            if (_files.TryGetValue(RemoveFragment(address), out var file))
            {
                return file;
            }
        }

        return null;
    }

    // The address of an image with the same file, or null if there is none
    public string? FindAddress(ReadOnlySpan<byte> file)
    {
        lock (_lock)
        {
            foreach (var (address, other) in _files)
            {
                if (file.SequenceEqual(other.Span))
                {
                    return address;
                }
            }
        }

        return null;
    }

    // The pixels of an image as a file, or null if they are not known. This is for programs that do not understand HTML.
    public byte[]? EncodePixels(string address)
    {
        ImageFile? image;
        lock (_lock)
        {
            image = _images.GetValueOrDefault(RemoveFragment(address));
        }

        return (image as BitmapFile)?.Encode();
    }

    public ImageAnimation[] GetAnimations()
    {
        var animations = new List<ImageAnimation>();
        lock (_lock)
        {
            foreach (var image in _images.Values)
            {
                if (image?.Animation is { } animation)
                {
                    animations.Add(animation);
                }
            }
        }

        return [.. animations];
    }

    public void NotifyAnimationAppeared()
    {
        AnimationAppeared?.Invoke();
    }

    // The element displays its alternative text instead of the image.
    public void AddFailure(string address)
    {
        SetImage(address, null);
    }

    // The host has not downloaded the image, but could do so later.
    public void Postpone(string address)
    {
        lock (_lock)
        {
            _pendingAddresses.Remove(address);
            _requests.Remove(address);
            _postponedAddresses.Add(address);
            _placeholderAddresses.Add(address);
        }
    }

    private ImageFile? Decode(ReadOnlySpan<byte> file, bool isSvg)
    {
        if (isSvg)
        {
            return SvgFile.Create(file, this);
        }

        var image = ImageDecoder.Decode(file, FileSettings.Limits.MaximumPixelCount);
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

    private void SetImage(string address, ImageFile? image)
    {
        lock (_lock)
        {
            _images[address] = image;
            _drawings.Remove(address);
            _requests.Remove(address);
            _pendingAddresses.Remove(address);
            _postponedAddresses.Remove(address);
            _placeholderAddresses.Remove(address);
        }
    }

    // Returns the images that the host still has to deliver. Each one appears only once until the host reports its result.
    public List<ImageRequest> DequeueRequests()
    {
        lock (_lock)
        {
            var requests = new List<ImageRequest>(_requests.Values);
            _pendingAddresses.UnionWith(_requests.Keys);
            _requests.Clear();
            return requests;
        }
    }

    // Removes all images that were not available, so that the document requests them again.
    public void ForgetFailures()
    {
        lock (_lock)
        {
            _postponedAddresses.Clear();
            foreach (var (address, image) in _images)
            {
                if (image is null)
                {
                    _images.Remove(address);
                }
            }
        }
    }

    public override bool HasPicture(Element element)
    {
        return Selector.FindSource(element) is not null;
    }

    public override bool NeedsLayoutWidth(Element element)
    {
        return Selector.NeedsLayoutWidth(element);
    }

    public override ReplacedContent? FindContent(Element element, float layoutWidth)
    {
        _layoutWidths[element] = layoutWidth;
        return FindContent(element);
    }

    public override ReplacedContent? FindContent(Element element)
    {
        float? layoutWidth = _layoutWidths.TryGetValue(element, out var width)
            ? width
            : null;
        if (layoutWidth is null && NeedsLayoutWidth(element))
        {
            return null;
        }

        if (Selector.FindSource(element, layoutWidth) is not { } source)
        {
            return null;
        }

        var text = source.Address.Trim();
        if (text.Length == 0)
        {
            return ReplacedContent.Unavailable;
        }

        // The host can perhaps recognize an address even if it is not valid.
        var address = element.Document.ResolveAddress(text)?.Href ?? text;
        var request = new ImageRequest(text, RemoveFragment(address), FindSize(element, HtmlAttribute.Width), FindSize(element, HtmlAttribute.Height));
        var content = Find(request, FindFragment(address), source.Density, (element.RenderingData as ElementStyle)?.Style, HasPlaceholders);
        return element is ObjectElement or EmbedElement && content?.Image is SvgFileView file
            ? file.Frame.CreateContent(source.Density)
            : content;
    }

    public override ReplacedContent? FindImage(string address, ComputedStyle? style = null)
    {
        return Find(new ImageRequest(address, RemoveFragment(address), null, null), FindFragment(address), 1, style, false);
    }

    public override ReplacedContent? FindImage(CssValue value, ComputedStyle style)
    {
        if (value is CssUrlValue url)
        {
            return FindImage(url.Address, style);
        }

        if (StyleImage.Find(value, style, this) is not { } image)
        {
            return null;
        }

        // The layout adds the zoom to the size itself. As in Chrome, an element with a gradient does not get any size from it.
        var file = image.File ?? new StyledImageFile(image, style, FileSettings.Limits);
        return image.HasFile
            ? image.NaturalSize.Scale(1 / style.EffectiveZoom, file)
            : new ReplacedContent(0, 0, null, null, file);
    }

    private static bool IsRemote(string address)
    {
        const string Protocol = "http:";
        const string SafeProtocol = "https:";
        return address.StartsWith(Protocol, StringComparison.OrdinalIgnoreCase) || address.StartsWith(SafeProtocol, StringComparison.OrdinalIgnoreCase);
    }

    private static string RemoveFragment(string address)
    {
        var index = address.IndexOf(FragmentMark);
        return index < 0
            ? address
            : address[..index];
    }

    // The part of the file that an address selects, or an empty text
    private static string FindFragment(string address)
    {
        var index = address.IndexOf(FragmentMark);
        return index < 0
            ? ""
            : address[(index + 1)..];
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

    private static float? FindSize(Element element, HtmlAttribute attribute)
    {
        return NumberRules.ParseNonNegativeInteger(element.GetAttribute(attribute)) is { } size
            ? size
            : null;
    }

    // An SVG file with elements that the page uses, such as filters. The image with the same address is another object, because that changes
    // with each of its sizes. The result is null if the file is missing or does not contain SVG.
    public SvgFile? FindDrawing(string address)
    {
        lock (_lock)
        {
            if (_drawings.TryGetValue(address, out var drawing))
            {
                return drawing;
            }

            if (FindFile(new ImageRequest(address, address, null, null), out var image) && image is SvgFile file && file.CreateCopy(this, address) is { } copy)
            {
                _drawings.Add(address, copy);
                return copy;
            }
        }

        return null;
    }

    // The result is false if the host has not delivered the file yet. The caller has the lock.
    private bool FindFile(ImageRequest request, out ImageFile? image)
    {
        if (_images.TryGetValue(request.Address, out image))
        {
            return true;
        }

        if (!DataAddress.IsData(request.Address))
        {
            if (!_pendingAddresses.Contains(request.Address) && !_postponedAddresses.Contains(request.Address))
            {
                _requests.TryAdd(request.Address, request);
            }

            return false;
        }

        image = DataAddress.FindContent(request.Address) is { } file
            ? Decode(file, DataAddress.HasSvgType(request.Address))
            : null;
        _images.Add(request.Address, image);
        return true;
    }

    // What an image consists of while its file is missing, or null if its place stays empty. The caller has the lock.
    private ReplacedContent? FindSubstitute(string address, bool canHavePlaceholder)
    {
        if (canHavePlaceholder && (IsBlocking || _placeholderAddresses.Contains(address)))
        {
            return ReplacedContent.Postponed;
        }

        return IsBlocking || _postponedAddresses.Contains(address)
            ? ReplacedContent.Unavailable
            : null;
    }

    private ReplacedContent? Find(ImageRequest request, string fragment, float density, ComputedStyle? style, bool canHavePlaceholder)
    {
        ImageFile? image;
        lock (_lock)
        {
            if (!FindFile(request, out image))
            {
                return FindSubstitute(request.Address, canHavePlaceholder);
            }
        }

        var ignoresDirection = style?.Shape.ImageOrientation is CssKeywordValue { Keyword: CssValueKeyword.None };
        if (ignoresDirection && image is BitmapFile bitmap && CanIgnoreDirection(request.Address))
        {
            image = bitmap.WithoutTurn();
        }
        else if (image is SvgFile drawing)
        {
            image = drawing.FindPart(fragment);
        }

        return image?.CreateContent(density) ?? ReplacedContent.Unavailable;
    }

    // As in browsers, a page cannot find out about the direction in the files of other servers.
    private bool CanIgnoreDirection(string address)
    {
        return !IsRemote(address)
            || (WebAddress.Parse(address) is { } imageAddress && WebAddress.Parse(_document?.Address ?? "")?.Origin == imageAddress.Origin);
    }
}
