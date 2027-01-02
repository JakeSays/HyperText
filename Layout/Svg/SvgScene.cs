using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using HyperText.Css;
using HyperText.Dom;
using HyperText.Dom.Geometry;
using HyperText.Dom.Svg;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Layers;
using HyperText.Style;

namespace HyperText.Layout.Svg;

// The SVG images of a page. They can refer to each other, for example for gradients.
internal class SvgScene
{
    private readonly Dictionary<SvgRootElement, Vector2> _rootSizes = [];
    private readonly Dictionary<SvgRootElement, BoxFragment> _rootBoxes = [];

    // The images whose HTML does not have boxes yet
    private readonly Queue<SvgRootElement> _newRoots = [];
    private readonly Dictionary<SvgRootElement, SvgRoot> _roots = [];
    private readonly Dictionary<SvgElement, SvgContainer> _contents = [];
    private readonly Dictionary<SvgElement, SvgContainer> _singleElements = [];
    private readonly SvgCycleFinder _cycles;

    // The boxes of the page. The texts of the images become new boxes that are not in the tree.
    public LayoutTree Tree { get; }

    public StyleEngine Styles => Tree.Engine;

    public ImageProvider Images => Tree.Images;

    public SvgReferenceFinder References { get; }

    public ShapeBudget Budget { get; }

    protected SvgScene(LayoutTree tree, int maximumShapeCount)
    {
        Tree = tree;
        References = new SvgReferenceFinder(this);
        Budget = new ShapeBudget(maximumShapeCount);
        _cycles = new SvgCycleFinder(this);
    }

    // The scene of an SVG file whose elements the page uses
    protected SvgScene(LayoutTree tree, SvgScene page)
    {
        Tree = tree;
        References = page.References;
        Budget = page.Budget;
        _cycles = new SvgCycleFinder(this);
    }

    // The fragment is the result of the layout for the whole page.
    public static SvgScene Create(LayoutTree tree, BoxFragment page, int maximumShapeCount)
    {
        var scene = new SvgScene(tree, maximumShapeCount);
        scene.AddPages([page]);
        return scene;
    }

    // Creates the scene of an SVG file whose elements the page uses, for example its filters.
    public virtual SvgScene CreateScene(LayoutTree tree)
    {
        return new SvgScene(tree, this);
    }

    // The fragments are the results of the layout, one for each page.
    protected void AddPages(ReadOnlySpan<BoxFragment> pages)
    {
        foreach (var page in pages)
        {
            FindRootSizes(page);
        }

        LayoutForeignObjects();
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
        var part = FindPart(element);
        var ownAspectRatio = (part?.ViewBox ?? element.ViewBox) is null
            ? new SvgAspectRatio(SvgAlignment.None)
            : element.AspectRatio;
        var transform = SvgViewBoxes.FindTransform(viewBox, part?.AspectRatio ?? ownAspectRatio, size);
        if (part?.Transform is { Matrix: var matrix })
        {
            var partTransform = new Matrix3x2(
                (float)matrix.M11,
                (float)matrix.M12,
                (float)matrix.M21,
                (float)matrix.M22,
                (float)matrix.M41,
                (float)matrix.M42);
            transform = partTransform * transform;
        }

        root = new SvgRoot(element, style, FindContentViewport(viewBox, size), size, transform, Tree.ImageScale);
        _roots.Add(element, root);
        if (!SvgViewBoxes.IsEmpty(viewBox))
        {
            new SvgTreeBuilder(this).AddChildren(root);
        }

        return root;
    }

    // The texts in the box of an "svg" element, in the order of the document. Copies do not count,
    // because the document only contains the original.
    public List<SvgText> FindTexts(SvgRootElement element)
    {
        return FindNodes<SvgText>(element).FindAll(static text => !text.IsCopy);
    }

    // The blocks with the characters of these texts
    public List<LayoutBlock> FindTextBlocks(SvgRootElement element)
    {
        return FindTexts(element).ConvertAll(static text => text.Block);
    }

    // The shapes in an element that others refer to, such as a pattern
    public SvgContainer GetContent(SvgElement element)
    {
        // A pattern can display the content of another one.
        var source = element is SvgPatternElement pattern
            ? FindContentElement(pattern) ?? element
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

    // The boxes of the HTML in an image. The size is in pixels of the screen. The container is null
    // for a copy.
    public BoxFragment? LayoutForeignObject(SvgForeignObjectElement element, PhysicalSize size, SvgContainer? container)
    {
        var image = container is null
            ? null
            : FindImage(container);
        var box = Tree.LayoutForeignObject(element, size, image);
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

    // The area of a pattern or a mask in CSS pixels, from the texts of its attributes. The bounds
    // are those of the shape. The percentages usually relate to the image that contains the
    // element, but a filter can have another viewport.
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

    // Gradients and similar elements do not have any bounds, so percentages usually do not have an
    // effect.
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
        return SvgNode.FindStyleTransform(element, style, box);
    }

    // Whether an element would have to draw itself again and again.
    public bool HasCycle(SvgElement resource)
    {
        return _cycles.HasCycle(resource);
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

    // An element and all others whose attributes it uses, because they refer to each other with
    // links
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

    // The element whose children a pattern displays, or null if there is none. Patterns that refer
    // to each other can share them.
    public static SvgPatternElement? FindContentElement(SvgPatternElement pattern)
    {
        return FindChain(pattern).Find(static element => element.FirstElementChild is not null);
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

    // What the URI of the file selects, if the element is the root of an SVG file.
    private SvgView? FindPart(SvgRootElement root)
    {
        return root == Tree.Document.DocumentElement
            ? Tree.ImagePart
            : null;
    }

    // An SVG file that is an image fills the place that it gets, even if it only has a fixed size.
    private DomRectangle? FindRootViewBox(SvgRootElement root, Vector2 size)
    {
        var viewBox = FindPart(root)?.ViewBox ?? root.ViewBox;
        if (viewBox is not null || Tree.ImageSize is null || Tree.IsFrame || root != Tree.Document.DocumentElement)
        {
            return viewBox;
        }

        var area = SvgTreeBuilder.FindArea(this, root, Styles.GetStyle(root).Style, size);
        return area.IsEmpty
            ? null
            : new DomRectangle(0, 0, area.Width, area.Height);
    }

    // Creates the boxes for the HTML in all images. They become a part of the tree, so that
    // everything that depends on the layout of the page can use them.
    private void LayoutForeignObjects()
    {
        while (_newRoots.TryDequeue(out var root))
        {
            if (!ContainsForeignObject(root))
            {
                continue;
            }

            var padding = _rootBoxes[root].Borders + _rootBoxes[root].Padding;
            var origin = Matrix3x2.CreateTranslation(padding.Left.ToSingle(), padding.Top.ToSingle());
            foreach (var element in FindNodes<SvgForeignObject>(root))
            {
                if (element.Box.Node.Parent is not null)
                {
                    Tree.ForeignBoxes.Add(new ForeignBox(element.Box, element.Offset, element.BoxTransform * element.FindScreenTransform() * origin));
                }
            }
        }
    }

    private static bool ContainsForeignObject(SvgRootElement root)
    {
        foreach (var node in root.Descendants)
        {
            if (node is SvgForeignObjectElement)
            {
                return true;
            }
        }

        return false;
    }

    // All nodes of one kind in the box of an "svg" element, in the order of the document
    private List<TNode> FindNodes<TNode>(SvgRootElement element)
        where TNode : SvgNode
    {
        var result = new List<TNode>();
        var nodes = new Stack<SvgNode>();
        nodes.Push(GetRoot(element));
        while (nodes.TryPop(out var node))
        {
            if (node is TNode match)
            {
                result.Add(match);
            }
            else if (node is SvgContainer { Children: var children })
            {
                for (var i = children.Count; i >= 1; i--)
                {
                    nodes.Push(children[i - 1]);
                }
            }
        }

        return result;
    }

    // The box with a shape, or null if the shape belongs to a pattern or something else that others
    // refer to
    private LayoutReplaced? FindImage(SvgContainer container)
    {
        SvgNode node = container;
        while (node is { Parent: { } parent } and not SvgResource)
        {
            node = parent;
        }

        return node is SvgRoot { Element: SvgRootElement root }
            ? _rootBoxes[root].Node as LayoutReplaced
            : null;
    }

    private SvgRoot? FindOuterRoot(SvgElement element)
    {
        // An image can be inside "foreignObject", and does not share its coordinates with the
        // one around that.
        var svg = element.OwnerSvg;
        while (svg is not null && !_rootSizes.ContainsKey(svg))
        {
            svg = svg.OwnerSvg;
        }

        return svg is null
            ? null
            : GetRoot(svg);
    }

    // Returns whether the box contains an image. The children of a large box remember the result
    // for the next page, if nothing in them changes until then.
    private bool FindRootSizes(BoxFragment box)
    {
        const int LargeChildCount = 8;
        var hasRoots = false;
        var boxes = new Stack<BoxFragment>();
        boxes.Push(box);
        while (boxes.TryPop(out var current))
        {
            if (current.Node is LayoutReplaced { Source: SvgRootElement root })
            {
                hasRoots = true;
                var content = new PhysicalRect(default, current.Size).Shrink(current.Borders + current.Padding).Size;
                _rootSizes[root] = new Vector2(content.Width.ToSingle(), content.Height.ToSingle()) / current.Style.EffectiveZoom;
                _rootBoxes[root] = current;
                _newRoots.Enqueue(root);
                continue;
            }

            var isLarge = current.Children.Length >= LargeChildCount && RuntimeHelpers.TryEnsureSufficientExecutionStack();
            foreach (var child in current.Children)
            {
                var fragment = child.Fragment;
                if (!isLarge)
                {
                    boxes.Push(fragment);
                    continue;
                }

                fragment.LacksDrawings = fragment.LacksDrawings || !FindRootSizes(fragment);
                hasRoots |= !fragment.LacksDrawings;
            }

            foreach (var item in current.Lines)
            {
                if (item.Box is { IsInlineBox: false } inlineBlock)
                {
                    boxes.Push(inlineBlock);
                }
            }
        }

        return hasRoots;
    }
}
