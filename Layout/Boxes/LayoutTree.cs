using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Threading;
using HyperText.Css;
using HyperText.Dom;
using HyperText.Dom.Svg;
using HyperText.Layout.Anchors;
using HyperText.Layout.Constraints;
using HyperText.Layout.Floats;
using HyperText.Layout.Forms;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Lists;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;
using HyperText.Layout.Timelines;
using HyperText.Style;
using HyperText.Style.Environment;
using HyperText.Style.Rules;
using HyperText.Style.Values;

namespace HyperText.Layout.Boxes;

// All boxes of a document, and what their layout depends on.
internal sealed class LayoutTree
{
    // Nested columns can start again so often that the layout of a few lines would only end after
    // hours.
    public const int DefaultMaximumColumnCount = 20_000;

    // The first position and five others, as in Chrome
    public const int DefaultMaximumPositionCount = 6;

    private readonly StyleEnvironment _environment;

    // The images whose file depends on the size of the window
    private readonly HashSet<Element> _adaptiveImages = [];

    // What the counter styles belong to. The style engine creates a new object after each change of
    // the style sheets.
    private StyleDefinitions _definitions;

    // Whether a text contains the number of a counter. Such a text can change although its element
    // stays the same.
    private bool _hasCounterTexts;

    // How much of the page above the document belongs to the header
    private LayoutUnit _headerBlockSize;

    // The number of columns so far in the current layout, or on the current page
    private int _columnCount;
    private uint _checkCount;

    // The places of all nodes in the order of the tree, or null as long as nothing depends on it
    private Dictionary<LayoutNode, int>? _placesInOrder;

    // Whether the boxes have changed since the last layout
    private bool _isOutdated;

    public Document Document { get; }

    // Whether the elements and blocks remember their boxes and lines, so that an update only has to
    // lay out what has changed.
    public bool KeepsBoxes { get; }

    // The styles of the elements
    public StyleEngine Engine { get; }

    public FontProvider Fonts { get; }

    public ImageProvider Images { get; }

    public CounterStyles CounterStyles { get; private set; }

    public GeneratedStyles Styles { get; }

    public FieldTexts Texts { get; }

    // The size of the window. The tree stays if it changes, because the cache of each box notices
    // this.
    public PhysicalSize WindowSize { get; private set; }

    // How many layouts of the page there were, including the current one. The caches distinguish
    // earlier results with it.
    public int LayoutNumber { get; private set; }

    // Whether the lines of a box run across those of its container. The window limits their length,
    // and the caches do not notice when this limit changes.
    public bool HasOrthogonalRoots { get; set; }

    // Whether ruby annotations or emphasis marks are somewhere in the document. As in Chrome, the
    // free space between all lines and blocks only counts then.
    public bool HasAnnotations { get; private set; }

    // How often absolute boxes became a part of finished columns. The caches distinguish earlier
    // results with it.
    public int ColumnNumber { get; set; }

    // How many columns a layout can create, or a single page on paper. Those that it creates again
    // with another height count as well. The last one contains the rest.
    public int MaximumColumnCount { get; set; } = DefaultMaximumColumnCount;

    public bool HasTooManyColumns => _columnCount > MaximumColumnCount;

    // How many positions the layout tries out for a box with the property "position-try-fallbacks",
    // including the first one
    public int MaximumPositionCount { get; set; } = DefaultMaximumPositionCount;

    // Whether the place of a box can depend on that of another one.
    public bool HasAnchors { get; set; }

    // Whether an absolute box has looked for an anchor, so that it can be invisible if the anchor
    // is missing.
    public bool HasAnchoredBoxes { get; set; }

    // Whether a box can start with the content at another place than its beginning, because of the
    // property "scroll-initial-target".
    public bool HasInitialTargets { get; set; }

    // The block with the caret of the editor, or null. The user has to see its whole text, so its
    // lines never end with an ellipsis.
    public Element? CaretElement { get; set; }

    // Whether a click above the first line leads to its start, and one below the last line to its
    // end. As in Chrome, only Windows considers how far to the side the click is.
    public bool UsesLineEdges { get; set; } = !OperatingSystem.IsWindows();

    // Whether an element has scroll buttons, scroll marks or a group of links that work like scroll
    // marks.
    public bool HasScrollParts { get; set; }

    // Finds the transforms of anchors.
    public TransformSource Transforms { get; set; } = TransformSource.None;

    // Which positions boxes had in earlier frames
    public PositionStore Positions { get; set; } = new();

    // The boxes that got their place beside an anchor since the last update of the styles
    public List<LayoutBox> AnchoredBoxes { get; } = [];

    // How far scrolling has moved the anchors
    public AnchorMoves AnchorMoves { get; } = new();

    // The boxes that need another layout, because the last one has used wrong distances for the
    // anchors in them
    public List<LayoutBox> MovedAnchorBoxes { get; } = [];

    // The part of the page that the user sees, for animations that depend on the scroll position.
    // It is null if nobody can scroll, as on paper.
    public PhysicalRect? VisibleArea { get; set; }

    // Another document whose content is above this one on paper, or null
    public LayoutTree? Header { get; }

    // The exact size of an SVG file that is an image of another page, or null if the document
    // itself defines its size.
    public PhysicalSize? ImageSize { get; }

    // The part of such a file that the other page displays, or null for the whole file
    public SvgView? ImagePart { get; }

    // Whether the document is an image of another page, so that its background is transparent.
    public bool IsImage { get; set; }

    // Whether the other page displays the image in a window, like the element "object". A drawing
    // that lacks a view box keeps its own scale there.
    public bool IsFrame { get; set; }

    // How much the other page distorts this image after the layout. Lines with a fixed width
    // compensate for it.
    public Vector2 ImageScale { get; set; } = Vector2.One;

    // The look of the scroll bars. Nobody can scroll on paper.
    public ScrollbarKind ScrollbarKind
    {
        get => IsPrint
            ? ScrollbarKind.Hidden
            : field;
        set;
    }

    // How far the user has scrolled the boxes
    public ScrollPositions ScrollPositions { get; set; } = new();

    // How far the user has scrolled the page itself. Fixed boxes and backgrounds follow the window.
    public PhysicalOffset WindowPosition { get; set; }

    // Whether the page looks different at another position of the window.
    public bool FollowsWindow { get; set; }

    // The HTML in SVG images. The painting code creates it after the layout of the page, because
    // its size depends on the image around it. An image in such HTML is after the one that contains
    // it.
    public List<ForeignBox> ForeignBoxes { get; } = [];

    // The sticky boxes and elements of the last layout
    public Dictionary<LayoutNode, StickyState> StickyBoxes { get; } = [];

    // Decides whether new scroll bars can appear during the current layout.
    public ScrollbarFreezer ScrollbarFreezer { get; } = new();

    // The boxes whose scroll bars have appeared or disappeared during the layout
    public HashSet<LayoutBox> ChangedScrollbarBoxes { get; } = [];

    // The boxes that can keep the lines for an earlier width. This is empty unless the user changes
    // the width of the window.
    public DistantBoxes DistantBoxes { get; } = new();

    // What the mouse does with one of the scroll bars, or null
    public ScrollbarPointer? ScrollbarPointer { get; set; }

    // How many pixels of the screen a CSS pixel has before the zoom of the page
    public float ScreenScale => _environment.Media.PixelRatio;

    // The same with the zoom of the page. The property "zoom" has its own factor in each style.
    public float PageScale => _environment.Zoom;

    // Whether the document is laid out for paper.
    public bool IsPrint => _environment.Media.IsPrint;

    public bool IsQuirksMode => Document.Mode is DocumentMode.Quirks;

    // Whether a line can be lower than the text of its block. This also counts for many documents
    // with an XHTML doctype.
    public bool HasQuirkyLines => Document.Mode is DocumentMode.Quirks or DocumentMode.LimitedQuirks;

    // The element whose overflow the window displays: the root element, or else the body.
    public Element? WindowScroller { get; private set; }

    // Creates the shapes for the property "shape-outside".
    public FloatShapeFactory FloatShapes { get; set; } = FloatShapeFactory.Empty;

    // Finds the size of a box with everything that hangs over its edges. This includes transforms,
    // so the painting code supplies it.
    public Func<BoxFragment, PhysicalSize> MeasureOverflow { get; set; } = static box => box.Size;

    // Finds the area inside the borders of a box, together with everything in it that the user
    // can see or scroll to.
    public Func<BoxFragment, PhysicalRect> MeasureContentArea { get; set; } = ScrollUpdater.FindVisibleArea;

    // Creates the object that finds the places of elements in the SVG image of a box.
    public Func<LayoutBox, ShapeMeasurer> CreateShapeMeasurer { get; set; } = static _ => ShapeMeasurer.Empty;

    // The box for the window, which contains the box of the root element.
    public LayoutBlock Root { get; private set; }

    public CancellationToken CancellationToken { get; private set; }

    // The style engine has to be up to date. A tree that keeps its boxes can be updated, but the
    // elements only remember one of them.
    public LayoutTree(
        StyleEngine engine,
        FontProvider fonts,
        ImageProvider images,
        CancellationToken cancellationToken = default,
        PhysicalSize? imageSize = null,
        bool keepsBoxes = false,
        LayoutTree? header = null,
        FieldTexts? texts = null,
        SvgView? imagePart = null)
    {
        Header = header;
        ImageSize = imageSize;
        ImagePart = imagePart;
        _environment = engine.Environment;
        KeepsBoxes = keepsBoxes;
        _definitions = engine.Definitions;
        Document = engine.Document;
        Engine = engine;
        Fonts = fonts;
        Images = images;
        CounterStyles = new CounterStyles(_definitions, _environment);
        Styles = new GeneratedStyles(_environment, IsQuirksMode);
        Texts = texts ?? FieldTexts.English;
        CancellationToken = cancellationToken;
        Build(false);
    }

    // Creates the boxes for the current state of the document. Elements in which nothing has
    // changed keep theirs, together with the finished layout. After a cancellation, the caller has
    // to repeat this.
    public void Update(CancellationToken cancellationToken = default)
    {
        CancellationToken = cancellationToken;
        Fonts.KeepShapes();
        var hasSameDefinitions = Engine.Definitions == _definitions;
        if (!hasSameDefinitions)
        {
            _definitions = Engine.Definitions;
            CounterStyles = new CounterStyles(_definitions, _environment);
        }

        Build(KeepsBoxes && hasSameDefinitions && !_hasCounterTexts);
    }

    // The size of the window can decide about the file of an image. The result is true if an update
    // is necessary.
    public bool InvalidateAdaptiveImages()
    {
        foreach (var image in _adaptiveImages)
        {
            ElementStyle.InvalidateLayout(image);
        }

        return _adaptiveImages.Count > 0;
    }

    public void AddAdaptiveImage(Element image)
    {
        _adaptiveImages.Add(image);
    }

    // Lays out all boxes. The fragment has the size of the window, and the page can be larger.
    public BoxFragment Layout(PhysicalSize windowSize, CancellationToken cancellationToken = default)
    {
        CancellationToken = cancellationToken;
        RemoveForeignBoxes();
        if (HasOrthogonalRoots && windowSize != WindowSize)
        {
            Build(false);
        }

        // The scroll bars that appeared during the last layout had an influence on the widths
        // around them. If anything is different now, these boxes start again, because an updated
        // page has to look like a new one.
        if (_isOutdated || windowSize != WindowSize || MovedAnchorBoxes.Count > 0 || DistantBoxes.AreOutdated)
        {
            ChangedScrollbarBoxes.RemoveWhere(ResetScrollbars);
        }

        DistantBoxes.StartLayout();

        foreach (var box in MovedAnchorBoxes)
        {
            box.InvalidateLayout();
        }

        MovedAnchorBoxes.Clear();
        _isOutdated = false;
        WindowSize = windowSize;
        _columnCount = 0;
        LayoutNumber++;
        return Layout(Root, windowSize);
    }

    // The place of a node among all others, where an ancestor is before its content
    public int GetPlaceInOrder(LayoutNode node)
    {
        if (_placesInOrder is null)
        {
            _placesInOrder = [];
            var nodes = new Stack<LayoutNode>();
            nodes.Push(Root);
            while (nodes.TryPop(out var next))
            {
                _placesInOrder.Add(next, _placesInOrder.Count);
                if (next is not LayoutContainer { Children: var children })
                {
                    continue;
                }

                for (var i = children.Count; i >= 1; i--)
                {
                    nodes.Push(children[i - 1]);
                }
            }
        }

        return _placesInOrder.GetValueOrDefault(node);
    }

    // Stops the work after a cancellation. A check of the token for every single box would cost
    // more time than it saves.
    public void CheckCancellation()
    {
        const int Interval = 256;
        _checkCount++;
        if (_checkCount % Interval == 0)
        {
            CancellationToken.ThrowIfCancellationRequested();
        }
    }

    // Returns false if there are already too many columns.
    public bool CountColumn()
    {
        _columnCount++;
        return !HasTooManyColumns;
    }

    // Prepares the layout of all pages of a document. The size is that of the area for the content
    // on the first page.
    public void StartPages(PhysicalSize size, CancellationToken cancellationToken)
    {
        CancellationToken = cancellationToken;
        if (HasOrthogonalRoots && size != WindowSize)
        {
            Build(false);
        }

        WindowSize = size;
        LayoutNumber++;
        if (Header is not null)
        {
            AttachHeader(Header, size, cancellationToken);
        }
    }

    // Puts the boxes of the header in front of those of the document. Both share the pages like two
    // neighboring blocks.
    private void AttachHeader(LayoutTree header, PhysicalSize pageSize, CancellationToken cancellationToken)
    {
        Root.Children.RemoveAll(child => child.Tree == header);
        foreach (var box in header.Root.Children)
        {
            box.Parent = header.Root;
        }

        header.StartPages(pageSize, cancellationToken);
        var direction = Root.Style.Direction;
        var pageBlockSize = direction.ToLogical(pageSize).Block;
        var headerBlockSize = LayoutUnit.Zero;
        foreach (var child in header.Layout(pageSize, cancellationToken).Children)
        {
            var bottom = child.Offset.Top + child.Fragment.Size.Height;
            headerBlockSize = LayoutUnit.Max(headerBlockSize, bottom);
        }

        // A document that fills its window only gets the rest of the page.
        _headerBlockSize = pageBlockSize > LayoutUnit.Zero
            ? LayoutUnit.FromRawValue(headerBlockSize.RawValue % pageBlockSize.RawValue)
            : LayoutUnit.Zero;
        for (var i = 0; i < header.Root.Children.Count; i++)
        {
            var box = header.Root.Children[i];
            box.Parent = Root;
            Root.Children.Insert(i, box);
        }
    }

    // Lays out one page. The token is that at the end of the page before, or null for the first
    // one.
    public LayoutResult LayoutPage(PhysicalSize size, BlockBreakToken? token)
    {
        _columnCount = 0;
        if (Header is not null)
        {
            Header._columnCount = 0;
        }

        var direction = Root.Style.Direction;
        var logicalSize = direction.ToLogical(size);
        var builder = new ConstraintSpaceBuilder(direction, true)
        {
            AvailableSize = logicalSize,
            PercentageSize = new LogicalSize(logicalSize.Inline, logicalSize.Block - _headerBlockSize),
            InlineAutoBehavior = AutoSizeBehavior.StretchImplicit,
            BlockAutoBehavior = AutoSizeBehavior.StretchImplicit,
            SharesAnnotationSpace = HasAnnotations,
        };
        var space = builder.Build();
        space.IsAnonymous = true;
        space.Fragmentainer = new FragmentainerSpace(FragmentainerKind.Page, logicalSize.Block);
        return Root.LayoutPage(space, token);
    }

    // Lays out the HTML in the element "foreignObject" of an SVG image. The new boxes become a part
    // of the box of the image, which is null for a copy or a pattern. The size is in pixels of the
    // screen.
    public BoxFragment? LayoutForeignObject(SvgForeignObjectElement element, PhysicalSize size, LayoutReplaced? image)
    {
        if (new LayoutTreeBuilder(this).BuildForeignObject(element) is not { } box)
        {
            return null;
        }

        if (image is not null)
        {
            box.Parent = image;
            image.Children.Add(box);
            _placesInOrder = null;
        }

        return Layout(box, size);
    }

    // Returns false if the box keeps its last layout together with the scroll bars.
    private bool ResetScrollbars(LayoutBox box)
    {
        if (DistantBoxes.ContainsAncestor(box))
        {
            return false;
        }

        box.ResetScrollbars();
        return true;
    }

    // An image gets new boxes for its HTML after each layout of the page.
    private void RemoveForeignBoxes()
    {
        if (ForeignBoxes.Count == 0)
        {
            return;
        }

        foreach (var box in ForeignBoxes)
        {
            box.Image.Children.Clear();
        }

        ForeignBoxes.Clear();
        _placesInOrder = null;
    }

    private static BoxFragment Layout(LayoutBox root, PhysicalSize size)
    {
        var direction = root.Style.Direction;
        var builder = new ConstraintSpaceBuilder(direction, true)
        {
            AvailableSize = direction.ToLogical(size),
            IsFixedInlineSize = true,
            IsFixedBlockSize = true,
            SharesAnnotationSpace = root.Tree.HasAnnotations,
        };
        var page = root.Layout(builder.Build()).Box;
        ScrollUpdater.Update(root.Tree, page);
        return page;
    }

    // The style of a box that does not belong to an element. Only the inherited properties are
    // those of the parent.
    public ComputedStyle CreateAnonymousStyle(ComputedStyle parent, StyleDisplay display, CssValueKeyword? direction = null)
    {
        return Styles.CreateAnonymous(parent, display, direction);
    }

    [MemberNotNull(nameof(Root))]
    private void Build(bool reusesBoxes)
    {
        HasOrthogonalRoots &= reusesBoxes;
        HasAnchors &= reusesBoxes;
        HasAnchoredBoxes &= reusesBoxes;
        HasInitialTargets &= reusesBoxes;
        AnchoredBoxes.Clear();
        _isOutdated = true;
        _placesInOrder = null;
        WindowScroller = FindWindowScroller(Document);
        Root = CreateRoot();
        var builder = new LayoutTreeBuilder(this, KeepsBoxes, reusesBoxes);
        builder.Build();
        _hasCounterTexts = builder.HasCounterTexts;
        var hadAnnotations = HasAnnotations;
        HasAnnotations = builder.HasAnnotations;
        if (builder.HasReusedBoxes && (_hasCounterTexts || HasAnnotations != hadAnnotations))
        {
            // This is the first text with a counter, and the counters in the old boxes are missing.
            // Or annotations have an influence on them now.
            Build(false);
        }
    }

    private static Element? FindWindowScroller(Document document)
    {
        if (document.DocumentElement is not { RenderingData: ElementStyle rootStyle } root)
        {
            return null;
        }

        return rootStyle.Style.HidesOverflow
            ? root
            : PropagatedStyles.FindBody(document) ?? root;
    }

    // The direction of the page is that of the body, or else of the root element.
    private LayoutBlock CreateRoot()
    {
        var source = (PropagatedStyles.FindBody(Document)?.RenderingData ?? Document.DocumentElement?.RenderingData) as ElementStyle;
        var defaultStyle = StyleBuilder.CreateDefault(_environment, Document);
        var builder = new StyleBuilder(_environment, null, defaultStyle, ComputedStyle.Initial, null, IsQuirksMode);
        builder.ChangeBox().Display = StyleDisplay.Block;
        if (source is not null)
        {
            var text = builder.ChangeText();
            text.Direction = source.Style.Text.Direction;
            text.WritingMode = source.Style.Text.WritingMode;
        }

        return new LayoutBlock(this, Document, new ComputedStyle(builder));
    }
}
