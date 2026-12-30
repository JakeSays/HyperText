using System;
using System.Collections.Generic;
using System.Text;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Addresses;
using HyperText.Dom.Svg;
using HyperText.Layout.Boxes;
using HyperText.Painting.Fonts;
using HyperText.Painting.Images;
using HyperText.Style;

namespace HyperText.Painting.Svg;

// Finds the elements that values such as "url(#gradient)" and "url(shapes.svg#filter)" refer to. All scenes of a page share this object.
internal sealed class SvgReferenceFinder
{
    // Everything after this is the name of an element in the file.
    private const char FragmentMark = '#';

    // The scene of the page itself
    private readonly SvgScene _mainScene;

    // The scenes of the other files
    private readonly Dictionary<Document, SvgScene> _otherScenes = [];

    public SvgReferenceFinder(SvgScene mainScene)
    {
        _mainScene = mainScene;
    }

    // The same as the next method, but an element that contains itself does not count.
    public SvgReference<TElement>? FindResource<TElement>(Element context, CssUrlValue url)
        where TElement : SvgElement
    {
        return FindElement<TElement>(context, url) is { } reference && !reference.Scene.HasCycle(reference.Element)
            ? reference
            : null;
    }

    // The context is the element whose style contains the value. An element that is not displayed does not count.
    public SvgReference<TElement>? FindElement<TElement>(Element context, CssUrlValue url)
        where TElement : SvgElement
    {
        return Find<TElement>(context, url) is { } reference && SvgScene.IsRendered(reference.Element)
            ? reference
            : null;
    }

    // In contrast to other elements, a filter also has an effect inside of an element that is not displayed.
    public SvgReference<SvgFilterElement>? FindFilter(Element context, CssUrlValue url)
    {
        return Find<SvgFilterElement>(context, url);
    }

    // The element that "use" copies. As in Chrome, it cannot come from a "data:" address. A file whose elements the page uses does not load anything itself,
    // but its copies in the page do.
    public SvgReference<SvgElement>? FindOriginal(SvgUseElement use, bool isCopy)
    {
        var scene = GetScene(use.Document);
        if (use.FindLinkTarget() is SvgElement original)
        {
            return new SvgReference<SvgElement>(original, scene);
        }

        if (use.Href.Length == 0 || use.Document.ResolveAddress(use.Href)?.Href is not { } address || DataAddress.IsData(address))
        {
            return null;
        }

        SplitAddress(address, out var file, out var id);
        var loader = isCopy
            ? _mainScene
            : scene;
        if (IsAddress(use.Document, file) || FindOtherScene(loader, file) is not { Tree.Document.DocumentElement: { } root } otherScene)
        {
            return null;
        }

        // The address of a whole file stands for its root.
        var element = id.Length == 0
            ? root
            : FindById(root, id);
        if (element is not SvgElement shape)
        {
            return null;
        }

        otherScene.Styles.AddTarget(shape);
        otherScene.Styles.Update(otherScene.Tree.CancellationToken);
        return new SvgReference<SvgElement>(shape, otherScene);
    }

    // The file of the element "image"
    public ReplacedContent? FindImage(SvgImageElement image, bool isCopy)
    {
        var scene = isCopy
            ? _mainScene
            : GetScene(image.Document);
        return scene.Images.FindContent(image);
    }

    private static Element? FindById(Element context, string id)
    {
        return context.FindReferencedElement(id)
            ?? context.FindReferencedElement(Encoding.UTF8.GetString(PercentEncoder.Decode(Encoding.UTF8.GetBytes(id))));
    }

    // The second text is empty if the address stands for the whole file.
    private static void SplitAddress(string address, out string file, out string id)
    {
        var mark = address.IndexOf(FragmentMark);
        file = mark < 0
            ? address
            : address[..mark];
        id = mark < 0
            ? ""
            : address[(mark + 1)..];
    }

    // Whether a file is the document itself.
    private static bool IsAddress(Document document, string file)
    {
        SplitAddress(document.Address, out var ownFile, out _);
        return file.Equals(ownFile, StringComparison.Ordinal);
    }

    private SvgScene GetScene(Document document)
    {
        return _otherScenes.GetValueOrDefault(document) ?? _mainScene;
    }

    private SvgReference<TElement>? Find<TElement>(Element context, CssUrlValue url)
        where TElement : SvgElement
    {
        var scene = GetScene(context.Document);
        var address = url.IsLocal
            ? url.Address
            : StyleAddresses.Resolve(context.Document, url);
        if (address is null)
        {
            return null;
        }

        SplitAddress(address, out var file, out var id);
        if (id.Length > 0 && !url.IsLocal && !IsAddress(context.Document, file))
        {
            if (FindOtherScene(scene, file) is not { Tree.Document.DocumentElement: { } root } otherScene)
            {
                return null;
            }

            scene = otherScene;
            context = root;
        }

        return FindById(context, id) is TElement element
            ? new SvgReference<TElement>(element, scene)
            : null;
    }

    // The result is null until the host delivers the file.
    private SvgScene? FindOtherScene(SvgScene scene, string address)
    {
        if ((scene.Images as ImageStore)?.FindDrawing(address) is not { } file)
        {
            return null;
        }

        var tree = file.GetTree();
        if (!_otherScenes.TryGetValue(tree.Document, out var otherScene))
        {
            otherScene = new SvgScene(tree, (SkiaFontProvider)tree.Fonts, _mainScene);
            _otherScenes.Add(tree.Document, otherScene);
        }

        return otherScene;
    }
}
