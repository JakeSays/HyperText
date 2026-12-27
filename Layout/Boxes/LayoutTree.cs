using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using Std.Html.Css;
using Std.Html.Dom;
using Std.Html.Dom.Elements;
using Std.Html.Dom.Svg;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Forms;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Lists;
using Std.Html.Layout.Styles;
using Std.Html.Layout.Text;
using Std.Html.Style;
using Std.Html.Style.Environment;
using Std.Html.Style.Rules;
using Std.Html.Style.Values;

namespace Std.Html.Layout.Boxes;

// All boxes of a document, and what their layout depends on.
internal sealed class LayoutTree
{
    private const float UsualScrollbarSize = 15;

    private readonly StyleEnvironment _environment;

    // The images whose file depends on the size of the window
    private readonly HashSet<Element> _adaptiveImages = [];

    // What the counter styles belong to. The style engine creates a new object after each change of the style sheets.
    private StyleDefinitions _definitions;

    // Whether a text contains the number of a counter. Such a text can change although its element stays the same.
    private bool _hasCounterTexts;

    public Document Document { get; }

    // Whether the elements and blocks remember their boxes and lines, so that an update only has to lay out what has changed.
    public bool KeepsBoxes { get; }

    // The styles of the elements
    public StyleEngine Engine { get; }

    public FontProvider Fonts { get; }

    public ImageProvider Images { get; }

    public CounterStyles CounterStyles { get; private set; }

    public GeneratedStyles Styles { get; }

    public FieldTexts Texts { get; }

    // The size of the window. The tree stays if it changes, because the cache of each box notices this.
    public PhysicalSize WindowSize { get; private set; }

    // How many layouts of the page there were, including the current one. The caches distinguish earlier results with it.
    public int LayoutNumber { get; private set; }

    // Whether the lines of a box run across those of its container. The window limits their length, and the caches do not notice when
    // this limit changes.
    public bool HasOrthogonalRoots { get; set; }

    // The exact size of an SVG file that is an image of another page, or null for every other document.
    public PhysicalSize? ImageSize { get; }

    // The width of a scroll bar in pixels of the screen. Scroll bars do not need any room here, except in text areas, which are
    // wide enough for one from the beginning.
    public LayoutUnit ScrollbarSize => LayoutUnit.FromPixels(MathF.Round(UsualScrollbarSize * ScreenScale));

    // How many pixels of the screen a CSS pixel has before the zoom of the page
    public float ScreenScale => _environment.Media.PixelRatio;

    // The same with the zoom of the page. The property "zoom" has its own factor in each style.
    public float PageScale => _environment.Zoom;

    public bool IsQuirksMode => Document.Mode is DocumentMode.Quirks;

    // Whether a line can be lower than the text of its block. This also counts for many documents with an XHTML doctype.
    public bool HasQuirkyLines => Document.Mode is DocumentMode.Quirks or DocumentMode.LimitedQuirks;

    // The element whose overflow the window displays: the root element, or else the body.
    public Element? WindowScroller { get; private set; }

    // The box for the window, which contains the box of the root element.
    public LayoutBlock Root { get; private set; }

    public CancellationToken CancellationToken { get; private set; }

    // The style engine has to be up to date. A tree that keeps its boxes can be updated, but the elements only remember one of them.
    public LayoutTree(
        StyleEngine engine,
        FontProvider fonts,
        ImageProvider images,
        CancellationToken cancellationToken = default,
        PhysicalSize? imageSize = null,
        bool keepsBoxes = false)
    {
        ImageSize = imageSize;
        _environment = engine.Environment;
        KeepsBoxes = keepsBoxes;
        _definitions = engine.Definitions;
        Document = engine.Document;
        Engine = engine;
        Fonts = fonts;
        Images = images;
        CounterStyles = new CounterStyles(_definitions);
        Styles = new GeneratedStyles(_environment, IsQuirksMode);
        Texts = FieldTexts.English;
        CancellationToken = cancellationToken;
        Build(false);
    }

    // Creates the boxes for the current state of the document. Elements in which nothing has changed keep theirs, together with the
    // finished layout. After a cancellation, the caller has to repeat this.
    public void Update(CancellationToken cancellationToken = default)
    {
        CancellationToken = cancellationToken;
        Fonts.KeepShapes();
        var hasSameDefinitions = Engine.Definitions == _definitions;
        if (!hasSameDefinitions)
        {
            _definitions = Engine.Definitions;
            CounterStyles = new CounterStyles(_definitions);
        }

        Build(KeepsBoxes && hasSameDefinitions && !_hasCounterTexts);
    }

    // The size of the window can decide about the file of an image. The result tells whether an update is necessary.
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
        if (HasOrthogonalRoots && windowSize != WindowSize)
        {
            Build(false);
        }

        WindowSize = windowSize;
        LayoutNumber++;
        return Layout(Root, windowSize);
    }

    // Lays out the HTML in the element "foreignObject" of an SVG image. The new boxes are not in the tree. The size is in pixels
    // of the screen.
    public BoxFragment? LayoutForeignObject(SvgForeignObjectElement element, PhysicalSize size)
    {
        return new LayoutTreeBuilder(this).BuildForeignObject(element) is { } box
            ? Layout(box, size)
            : null;
    }

    private static BoxFragment Layout(LayoutBox root, PhysicalSize size)
    {
        var direction = root.Style.Direction;
        var builder = new ConstraintSpaceBuilder(direction, true)
        {
            AvailableSize = direction.ToLogical(size),
            IsFixedInlineSize = true,
            IsFixedBlockSize = true,
        };
        return root.Layout(builder.Build()).Box;
    }

    // The style of a box that does not belong to an element. Only the inherited properties are those of the parent.
    public ComputedStyle CreateAnonymousStyle(ComputedStyle parent, StyleDisplay display, CssValueKeyword? direction = null)
    {
        return Styles.CreateAnonymous(parent, display, direction);
    }

    [MemberNotNull(nameof(Root))]
    private void Build(bool reusesBoxes)
    {
        HasOrthogonalRoots &= reusesBoxes;
        WindowScroller = FindWindowScroller(Document);
        Root = CreateRoot();
        var builder = new LayoutTreeBuilder(this, KeepsBoxes, reusesBoxes);
        builder.Build();
        _hasCounterTexts = builder.HasCounterTexts;
        if (builder is { HasCounterTexts: true, HasReusedBoxes: true })
        {
            // This is the first text with a counter, and the counters in the old boxes are missing.
            Build(false);
        }
    }

    private static Element? FindWindowScroller(Document document)
    {
        if (document.DocumentElement is not { RenderingData: ElementStyle rootStyle } root)
        {
            return null;
        }

        var hasVisibleOverflow = !rootStyle.Style.HasClippedOverflow;
        return hasVisibleOverflow && root is HtmlElement { Tag: HtmlTag.Html } && document.Body is { } body
            ? body
            : root;
    }

    // The direction of the page is that of the body, or else of the root element.
    private LayoutBlock CreateRoot()
    {
        var source = (Document.Body?.RenderingData ?? Document.DocumentElement?.RenderingData) as ElementStyle;
        var defaultStyle = StyleBuilder.CreateDefault(_environment);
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
