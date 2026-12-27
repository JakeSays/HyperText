using System.Collections.Generic;
using System.Numerics;
using System.Text;
using Std.Html.Css;
using Std.Html.Css.Values;
using Std.Html.Dom;
using Std.Html.Dom.Addresses;
using Std.Html.Dom.Geometry;
using Std.Html.Dom.Svg;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Painting.Fonts;
using Std.Html.Painting.Geometry;
using Std.Html.Painting.Layers;
using Std.Html.Painting.Pages;
using Std.Html.Style;

namespace Std.Html.Painting.Svg;

// The SVG images of a page. They can refer to each other, for example for gradients.
internal sealed class SvgScene
{
    private readonly Dictionary<SvgRootElement, Vector2> _rootSizes = [];
    private readonly Dictionary<SvgRootElement, SvgRoot> _roots = [];
    private readonly Dictionary<SvgElement, SvgContainer> _contents = [];
    private readonly Dictionary<SvgElement, SvgContainer> _singleElements = [];
    private readonly SvgCycleFinder _cycles;

    // The boxes of the page. The texts of the images become new boxes that are not in the tree.
    public LayoutTree Tree { get; }

    public StyleEngine Styles => Tree.Engine;

    public SkiaFontProvider Fonts { get; }

    public ImageProvider Images => Tree.Images;

    public SvgPatterns Patterns { get; }

    public RenderingLimits Limits { get; }

    // The filters around the current place. A filter can display an element, but not one that uses the same filter.
    public HashSet<SvgFilterElement> ActiveFilters { get; } = [];

    // How many more elements can become visible. Everything after that is missing.
    public int RemainingNodeCount { get; set; }

    // The same for the drawing. Symbols and masks draw their elements again at every place.
    public int RemainingDrawingCount { get; set; }

    private SvgScene(LayoutTree tree, SkiaFontProvider fonts, RenderingLimits limits)
    {
        Tree = tree;
        Fonts = fonts;
        Limits = limits;
        RemainingNodeCount = limits.MaximumShapeCount;
        RemainingDrawingCount = limits.MaximumShapeCount;
        _cycles = new SvgCycleFinder(this);
        Patterns = new SvgPatterns(this);
    }

    // The fragment is the result of the layout for the whole page.
    public static SvgScene Create(LayoutTree tree, BoxFragment page, SkiaFontProvider fonts, RenderingLimits limits)
    {
        var scene = new SvgScene(tree, fonts, limits);
        scene.FindRootSizes(page);
        return scene;
    }

    // The shapes in the box of an "svg" element
    public SvgRoot GetRoot(SvgRootElement element)
    {
        if (_roots.TryGetValue(element, out var root))
        {
            return root;
        }

        var style = Styles.GetStyle(element).Style;
        var size = _rootSizes.GetValueOrDefault(element);
        var viewBox = FindRootViewBox(element, size);
        var aspectRatio = element.ViewBox is null
            ? new SvgAspectRatio(SvgAlignment.None)
            : element.AspectRatio;
        root = new SvgRoot(
            element,
            style,
            FindContentViewport(viewBox, size),
            size,
            SvgViewBoxes.FindTransform(viewBox, aspectRatio, size));
        _roots.Add(element, root);
        if (!SvgViewBoxes.IsEmpty(viewBox))
        {
            new SvgTreeBuilder(this).AddChildren(root);
        }

        return root;
    }

    // The shapes in an element that others refer to, such as a pattern
    public SvgContainer GetContent(SvgElement element)
    {
        // A pattern can display the content of another one.
        var source = element is SvgPatternElement pattern
            ? SvgPatterns.FindContentElement(pattern) ?? element
            : element;
        if (!_contents.TryGetValue(source, out var content))
        {
            var style = Styles.GetStyle(source).Style;
            var viewport = FindViewport(source);
            var transform = source is SvgMarkerElement marker
                ? SvgViewBoxes.FindTransform(marker.ViewBox, marker.AspectRatio, FindMarkerSize(marker))
                : Matrix3x2.Identity;
            content = new SvgResource(source, style, viewport, FindOuterRoot(source), transform);
            _contents.Add(source, content);
            new SvgTreeBuilder(this).AddChildren(content);
        }

        return content;
    }

    // Any element that a filter displays. The container only has this element.
    public SvgContainer GetSingleElement(SvgElement element)
    {
        if (!_singleElements.TryGetValue(element, out var container))
        {
            var style = Styles.GetStyle(element).Style;
            container = new SvgResource(element, style, FindViewport(element), FindOuterRoot(element), Matrix3x2.Identity);
            _singleElements.Add(element, container);
            new SvgTreeBuilder(this).AddElement(element, container);
        }

        return container;
    }

    // The boxes of the HTML in an image. The size is in pixels of the screen.
    public BoxFragment? LayoutForeignObject(SvgForeignObjectElement element, PhysicalSize size)
    {
        var box = Tree.LayoutForeignObject(element, size);
        if (box is not null)
        {
            FindRootSizes(box);
        }

        return box;
    }

    public Vector2 FindMarkerSize(SvgMarkerElement marker)
    {
        // The usual size of a marker
        const float UsualSize = 3;
        var reader = new SvgLengthReader(Styles, marker, Styles.GetStyle(marker).Style, FindViewport(marker));
        return new Vector2(
            reader.ReadPixels("markerWidth", SvgAxis.Horizontal, UsualSize),
            reader.ReadPixels("markerHeight", SvgAxis.Vertical, UsualSize));
    }

    // The area of a pattern or a mask in CSS pixels, from the texts of its attributes. The bounds are those of the shape. The
    // percentages usually relate to the image that contains the element, but a filter can have another viewport.
    public PaintRect FindRectangle(
        SvgElement element,
        SvgUnits units,
        PaintRect bounds,
        string? x,
        string? y,
        string? width,
        string? height,
        float defaultPosition,
        float defaultSize,
        Vector2? viewport = null)
    {
        var isRelative = units is SvgUnits.ObjectBoundingBox;
        var usedViewport = isRelative
            ? Vector2.One
            : viewport ?? FindViewport(element);
        var reader = new SvgLengthReader(Styles, element, Styles.GetStyle(element).Style, usedViewport);
        var position = new Vector2(
            reader.ReadText(x, SvgAxis.Horizontal, defaultPosition),
            reader.ReadText(y, SvgAxis.Vertical, defaultPosition));
        var size = new Vector2(
            reader.ReadText(width, SvgAxis.Horizontal, defaultSize),
            reader.ReadText(height, SvgAxis.Vertical, defaultSize));
        if (isRelative)
        {
            position = bounds.TopLeft + (position * bounds.Size);
            size *= bounds.Size;
        }

        return PaintRect.FromSize(position.X, position.Y, size.X, size.Y);
    }

    // The transformation of a gradient or a pattern. The first element that has any decides.
    public Matrix3x2 FindPaintTransform<TElement>(List<TElement> chain)
        where TElement : SvgElement
    {
        foreach (var element in chain)
        {
            var style = Styles.GetStyle(element).Style;
            if (StackingRules.HasTransform(style))
            {
                return FindResourceTransform(element, style);
            }
        }

        return Matrix3x2.Identity;
    }

    // An element such as a gradient does not have any bounds, so percentages usually do not have an effect.
    public Matrix3x2 FindResourceTransform(SvgElement element, ComputedStyle style)
    {
        if (!StackingRules.HasTransform(style))
        {
            return Matrix3x2.Identity;
        }

        var viewport = FindViewport(element);
        var box = style.Effect.TransformBox is CssValueKeyword.ViewBox
            ? new PaintRect(0, 0, viewport.X, viewport.Y)
            : default;
        return SvgNode.FindStyleTransform(style, box);
    }

    // The same as the next method, but an element that contains itself does not count.
    public TElement? FindResource<TElement>(Element context, CssUrlValue url)
        where TElement : SvgElement
    {
        return FindElement<TElement>(context, url) is { } element && !_cycles.HasCycle(element)
            ? element
            : null;
    }

    // Finds the element that a value such as "url(#gradient)" refers to. An element that is not displayed does not count.
    public TElement? FindElement<TElement>(Element context, CssUrlValue url)
        where TElement : SvgElement
    {
        return FindTarget(context, url) is TElement element && IsRendered(element)
            ? element
            : null;
    }

    // In contrast to other elements, a filter also has an effect inside of an element that is not displayed.
    public static SvgFilterElement? FindFilter(Element context, CssUrlValue url)
    {
        return FindTarget(context, url) as SvgFilterElement;
    }

    private static Element? FindTarget(Element context, CssUrlValue url)
    {
        if (!url.IsLocal)
        {
            return null;
        }

        var id = url.Address[1..];
        return context.FindReferencedElement(id)
            ?? context.FindReferencedElement(Encoding.UTF8.GetString(PercentEncoder.Decode(Encoding.UTF8.GetBytes(id))));
    }

    // Whether neither the element nor any other around it is hidden with "display: none".
    public static bool IsRendered(Element element)
    {
        for (var ancestor = element; ancestor is not null; ancestor = ancestor.GetComposedParent() as Element)
        {
            if (ancestor.RenderingData is not ElementStyle { Style.Box.Display.IsNone: false })
            {
                return false;
            }
        }

        return true;
    }

    // An element and all others whose attributes it uses, because they refer to each other with links
    public static List<TElement> FindChain<TElement>(TElement start)
        where TElement : SvgElement
    {
        var chain = new List<TElement> { start };
        while (chain[^1].FindLinkTarget() is TElement next && IsRendered(next) && !chain.Contains(next))
        {
            chain.Add(next);
        }

        return chain;
    }

    // The size that percentages in this element relate to
    public Vector2 FindViewport(SvgElement element)
    {
        switch (element.ViewportElement)
        {
            case SvgRootElement root when _rootSizes.TryGetValue(root, out var size):
                return FindContentViewport(FindRootViewBox(root, size), size);
            case SvgRootElement svg:
                return FindContentViewport(svg.ViewBox, SvgTreeBuilder.FindArea(this, svg, Styles.GetStyle(svg).Style, FindViewport(svg)).Size);
            case { } other:
                return FindViewport(other);
            default:
                return default;
        }
    }

    // The coordinates in an image are those of its view box, or else CSS pixels.
    public static Vector2 FindContentViewport(DomRectangle? viewBox, Vector2 size)
    {
        return viewBox is { Width: > 0, Height: > 0 } box
            ? new Vector2((float)box.Width, (float)box.Height)
            : size;
    }

    // An SVG file that is an image fills the place that it gets, even if it only has a fixed size.
    private DomRectangle? FindRootViewBox(SvgRootElement root, Vector2 size)
    {
        if (root.ViewBox is not null || Tree.ImageSize is null || root != Tree.Document.DocumentElement)
        {
            return root.ViewBox;
        }

        var area = SvgTreeBuilder.FindArea(this, root, Styles.GetStyle(root).Style, size);
        return area.IsEmpty
            ? null
            : new DomRectangle(0, 0, area.Width, area.Height);
    }

    private SvgRoot? FindOuterRoot(SvgElement element)
    {
        // An image can be inside of "foreignObject", and does not share its coordinates with the one around that.
        var svg = element.OwnerSvg;
        while (svg is not null && !_rootSizes.ContainsKey(svg))
        {
            svg = svg.OwnerSvg;
        }

        return svg is null
            ? null
            : GetRoot(svg);
    }

    private void FindRootSizes(BoxFragment box)
    {
        var boxes = new Stack<BoxFragment>();
        boxes.Push(box);
        while (boxes.TryPop(out var current))
        {
            if (current.Node is LayoutReplaced { Source: SvgRootElement root })
            {
                var content = new PhysicalRect(default, current.Size).Shrink(current.Borders + current.Padding).Size;
                _rootSizes[root] = new Vector2(content.Width.ToSingle(), content.Height.ToSingle()) / current.Style.EffectiveZoom;
                continue;
            }

            foreach (var child in current.Children)
            {
                boxes.Push(child.Fragment);
            }

            foreach (var item in current.Lines)
            {
                if (item.Box is { IsInlineBox: false } inlineBlock)
                {
                    boxes.Push(inlineBlock);
                }
            }
        }
    }
}
