using System;
using System.Collections.Generic;
using System.Threading;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Uris;
using HyperText.Layout.Boxes;
using HyperText.Layout.Loading;
using HyperText.Style;
using HyperText.Style.Images;

namespace HyperText.Layout.Images;

// The images of a document. This class never loads anything: it lists the URIs that are missing,
// and the host adds them. Derived classes read the files.
internal abstract class DocumentImages : ImageProvider
{
    // Everything after this only selects a part of a file.
    private const char FragmentMark = '#';

    private readonly Document? _document;

    // The host can add an image while another thread still creates the boxes.
    private readonly Lock _lock = new();

    // An image is null if the host does not deliver it.
    private readonly Dictionary<string, ContentImage?> _images = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ResourceRequest> _requests = new(StringComparer.Ordinal);

    // The images that the host loads at the moment
    private readonly HashSet<string> _pendingUris = new(StringComparer.Ordinal);

    // The images that the host has not downloaded. The page only requests them again after a call
    // of "ForgetFailures".
    private readonly HashSet<string> _postponedUris = new(StringComparer.Ordinal);

    // The images with a placeholder, which stays visible during the download.
    private readonly HashSet<string> _placeholderUris = new(StringComparer.Ordinal);

    // The SVG files whose elements the page uses
    private readonly Dictionary<string, ContentImage> _drawings = new(StringComparer.Ordinal);

    // The widths in the layout for images whose file depends on it, in CSS pixels
    private readonly Dictionary<Element, float> _layoutWidths = [];

    // Chooses between the images for different screens. The owner replaces it when the size of the
    // window changes.
    public ImageSourceSelector Selector { get; set; }

    // Stops the layout of the SVG files together with that of the page.
    public CancellationToken CancellationToken { get; set; }

    // Whether an image that the host has not added yet counts as missing. Otherwise its place stays
    // empty until it arrives.
    public bool IsBlocking { get; set; }

    // Whether an image that is not downloaded has a placeholder. Otherwise it looks the same as a
    // missing one.
    public bool HasPlaceholders { get; set; }

    // The document only matters for "image-orientation".
    protected DocumentImages(ImageSourceSelector selector, Document? document)
    {
        Selector = selector;
        _document = document;
    }

    // Adds a file that the host has loaded. The URI has to be that of the request. The result is
    // null if the file does not contain an image that we can display.
    public virtual ReplacedContent? Add(string uri, ReadOnlyMemory<byte> file)
    {
        var image = Read(file, null, uri);
        SetImage(uri, image);
        return image?.CreateContent(1);
    }

    // The element displays its alternative text instead of the image.
    public void AddFailure(string uri)
    {
        SetImage(uri, null);
    }

    // The host has not downloaded the image, but could do so later.
    public void Postpone(string uri)
    {
        lock (_lock)
        {
            _pendingUris.Remove(uri);
            _requests.Remove(uri);
            _postponedUris.Add(uri);
            _placeholderUris.Add(uri);
        }
    }

    // Returns the images that the host still has to deliver. Each one appears only once until the
    // host reports its result.
    public List<ResourceRequest> DequeueRequests()
    {
        lock (_lock)
        {
            var requests = new List<ResourceRequest>(_requests.Values);
            _pendingUris.UnionWith(_requests.Keys);
            _requests.Clear();
            return requests;
        }
    }

    // Removes all images that were not available, so that the document requests them again.
    public void ForgetFailures()
    {
        lock (_lock)
        {
            _postponedUris.Clear();
            foreach (var (uri, image) in _images)
            {
                if (image is null)
                {
                    _images.Remove(uri);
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

        var text = source.Uri.Trim();
        if (text.Length == 0)
        {
            return ReplacedContent.Unavailable;
        }

        // The host can perhaps recognize a URI even if it is not valid.
        var uri = element.Document.ResolveUri(text)?.Href ?? text;
        var request = new ResourceRequest(
            ResourceKind.Image,
            text,
            RemoveFragment(uri),
            FindSize(element, HtmlAttribute.Width),
            FindSize(element, HtmlAttribute.Height));
        var content = Find(request, FindFragment(uri), source.Density, (element.RenderingData as ElementStyle)?.Style, HasPlaceholders);
        return element is ObjectElement or EmbedElement && content?.Image is { } image
            ? image.Frame.CreateContent(source.Density)
            : content;
    }

    public override ReplacedContent? FindImage(string uri, ComputedStyle? style = null)
    {
        return Find(CreateRequest(uri), FindFragment(uri), 1, style, false);
    }

    public override ReplacedContent? FindImage(CssValue value, ComputedStyle style)
    {
        return value is CssUrlValue url
            ? FindImage(url.Uri, style)
            : FindOtherImage(value, style);
    }

    // The image with the same URI is another object, because that changes with each of its sizes.
    public override LayoutTree? FindDrawing(string uri)
    {
        ContentImage? drawing;
        lock (_lock)
        {
            if (!_drawings.TryGetValue(uri, out drawing))
            {
                if (!FindFile(CreateRequest(uri), out var image) || image is null || CreateDrawing(image, uri) is not { } newDrawing)
                {
                    return null;
                }

                drawing = newDrawing;
                _drawings.Add(uri, drawing);
            }
        }

        return FindTree(drawing);
    }

    // Reads a file. The caller knows whether it is an SVG file, or the value is null. The result is
    // null if we cannot display the file.
    protected abstract ContentImage? Read(ReadOnlyMemory<byte> file, bool? isSvg, string uri);

    // An image from a style that is something else than a single file, such as a gradient
    protected abstract ReplacedContent? FindOtherImage(CssValue value, ComputedStyle style);

    // The same SVG file as a document whose elements the page can use. The result is null for all
    // other files. The URI is that of the file.
    protected abstract ContentImage? CreateDrawing(ContentImage image, string uri);

    // The boxes of such a document
    protected abstract LayoutTree? FindTree(ContentImage drawing);

    // The file for a URI if it is there already, without the part that the URI selects
    protected ContentImage? FindLoadedImage(string uri)
    {
        lock (_lock)
        {
            return _images.GetValueOrDefault(RemoveFragment(uri));
        }
    }

    // All images that are there already, with their URIs
    protected List<KeyValuePair<string, ContentImage>> GetLoadedImages()
    {
        var images = new List<KeyValuePair<string, ContentImage>>();
        lock (_lock)
        {
            foreach (var (uri, image) in _images)
            {
                if (image is not null)
                {
                    images.Add(new KeyValuePair<string, ContentImage>(uri, image));
                }
            }
        }

        return images;
    }

    // Whether something about an image is known already, even if that is a failure.
    protected bool IsKnown(string uri)
    {
        lock (_lock)
        {
            return _images.ContainsKey(uri);
        }
    }

    protected void SetImage(string uri, ContentImage? image)
    {
        lock (_lock)
        {
            _images[uri] = image;
            _drawings.Remove(uri);
            _requests.Remove(uri);
            _pendingUris.Remove(uri);
            _postponedUris.Remove(uri);
            _placeholderUris.Remove(uri);
        }
    }

    protected static bool IsRemote(string uri)
    {
        const string Protocol = "http:";
        const string SafeProtocol = "https:";
        return uri.StartsWith(Protocol, StringComparison.OrdinalIgnoreCase) || uri.StartsWith(SafeProtocol, StringComparison.OrdinalIgnoreCase);
    }

    protected static string RemoveFragment(string uri)
    {
        var index = uri.IndexOf(FragmentMark);
        return index < 0
            ? uri
            : uri[..index];
    }

    // The part of the file that a URI selects, or an empty text
    private static string FindFragment(string uri)
    {
        var index = uri.IndexOf(FragmentMark);
        return index < 0
            ? ""
            : uri[(index + 1)..];
    }

    private static ResourceRequest CreateRequest(string uri)
    {
        return new ResourceRequest(ResourceKind.Image, uri, RemoveFragment(uri));
    }

    private static float? FindSize(Element element, HtmlAttribute attribute)
    {
        return NumberRules.ParseNonNegativeInteger(element.GetAttribute(attribute)) is { } size
            ? size
            : null;
    }

    // The result is false if the host has not delivered the file yet. The caller has the lock.
    private bool FindFile(ResourceRequest request, out ContentImage? image)
    {
        if (_images.TryGetValue(request.ResolvedUri, out image))
        {
            return true;
        }

        if (!DataUri.IsData(request.ResolvedUri))
        {
            if (!_pendingUris.Contains(request.ResolvedUri) && !_postponedUris.Contains(request.ResolvedUri))
            {
                _requests.TryAdd(request.ResolvedUri, request);
            }

            return false;
        }

        image = DataUri.FindContent(request.ResolvedUri) is { } file
            ? Read(file, DataUri.HasSvgType(request.ResolvedUri), request.ResolvedUri)
            : null;
        _images.Add(request.ResolvedUri, image);
        return true;
    }

    // What an image consists of while its file is missing, or null if its place stays empty. The
    // caller has the lock.
    private ReplacedContent? FindSubstitute(string uri, bool canHavePlaceholder)
    {
        if (canHavePlaceholder && (IsBlocking || _placeholderUris.Contains(uri)))
        {
            return ReplacedContent.Postponed;
        }

        return IsBlocking || _postponedUris.Contains(uri)
            ? ReplacedContent.Unavailable
            : null;
    }

    private ReplacedContent? Find(ResourceRequest request, string fragment, float density, ComputedStyle? style, bool canHavePlaceholder)
    {
        ContentImage? image;
        lock (_lock)
        {
            if (!FindFile(request, out image))
            {
                return FindSubstitute(request.ResolvedUri, canHavePlaceholder);
            }
        }

        if (image is null)
        {
            return ReplacedContent.Unavailable;
        }

        var ignoresDirection = style?.Shape.ImageOrientation is CssKeywordValue { Keyword: CssValueKeyword.None };
        if (ignoresDirection && CanIgnoreDirection(request.ResolvedUri))
        {
            image = image.WithoutTurn();
        }

        return image.FindPart(fragment).CreateContent(density);
    }

    // As in browsers, a page cannot find out about the direction in the files of other servers.
    private bool CanIgnoreDirection(string uri)
    {
        return !IsRemote(uri)
            || (WebUri.Parse(uri) is { } imageUri && WebUri.Parse(_document?.Uri ?? "")?.Origin == imageUri.Origin);
    }
}
