using System;
using System.Threading;
using HyperText.Css;
using HyperText.Dom;
using HyperText.Layout.Anchors;
using HyperText.Layout.Boxes;
using HyperText.Layout.Floats;
using HyperText.Layout.Forms;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Images;
using HyperText.Layout.Planes;
using HyperText.Layout.ScrollMarks;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Layout.Svg;
using HyperText.Layout.Text;
using HyperText.Layout.Timelines;
using HyperText.Style;
using HyperText.Style.Environment;
using HyperText.Style.Images;
using HyperText.Style.Values;

namespace HyperText.Layout.Pages;

// Runs all stages of the layout of a document: styles, fonts, boxes and places. It repeats them
// while the styles still depend on the result, for example because of "@container". Only one thread
// at a time can use it, because the document belongs to that thread as well.
internal abstract class DocumentLayout : IDisposable
{
    private readonly Document _document;
    private readonly CssParserContext _parserContext;
    private readonly LayoutLimits _limits;
    private readonly ImageFormats _imageFormats;

    // The boxes, or null if all of them have to be created again, for example because of other
    // fonts
    private LayoutTree? _tree;

    // Whether the document has changed since the boxes were created. Most of them stay the same
    // then.
    private bool _isTreeOutdated;

    // Which of several positions boxes beside anchors had in the last frame. This stays the same if
    // all boxes are created again.
    private readonly PositionStore _positions = new();

    // The state of the document for these boxes. An editor needs styles between two layouts, so the
    // changes of styles alone do not show whether the boxes are still right.
    private long _changeCount;

    // The block with the caret of the editor, or null
    private Element? _caretElement;

    public StyleEngine Styles { get; }

    public abstract DocumentImages Images { get; }

    public DocumentFonts DocumentFonts { get; }

    // The look of the scroll bars in the page. Those of the window belong to the caller.
    public ScrollbarKind ScrollbarKind
    {
        get;
        set
        {
            if (value != field)
            {
                field = value;
                _tree = null;
            }
        }
    }

    // The words that form fields contain in addition to the content of the document
    public FieldTexts Texts
    {
        get;
        set
        {
            if (value != field)
            {
                field = value;
                _tree = null;
            }
        }
    } = FieldTexts.English;

    // How far the user has scrolled the boxes
    public ScrollPositions ScrollPositions { get; } = new();

    // The scroll buttons and marks of the last layout, and which marks are the current ones
    public ScrollMarkStore ScrollMarks { get; } = new();

    // What the mouse does with one of the scroll bars in the page, or null
    public ScrollbarPointer? ScrollbarPointer { get; set; }

    // The part of the page that the user sees, in pixels of the screen, or null for the start of
    // the page. Animations can depend on it.
    public PhysicalRect? VisibleArea { get; set; }

    // Whether the page looks different after a change of the visible area.
    public bool DependsOnVisibleArea => Styles.Animations is { Clock: not null, DependsOnLayout: true } || _tree is { FollowsWindow: true };

    protected DocumentLayout(Document document, DocumentFonts fonts, LayoutLimits limits, ImageFormats imageFormats)
    {
        _document = document;
        DocumentFonts = fonts;
        _limits = limits;
        _imageFormats = imageFormats;
        Styles = new StyleEngine(document, fonts.Environment, limits.Styles, limits.StyleSheets, imageFormats);
        _parserContext = new CssParserContext(
            document.Format is DocumentFormat.Html,
            document.Mode is DocumentMode.Quirks,
            limits.StyleSheets);
    }

    public void Dispose()
    {
        Styles.Dispose();
    }

    // Changes the block with the caret of the editor, which can be null. The lines of this block
    // are complete, even if its style cuts off long ones. The result is true if the page looks
    // different because of it.
    public bool ChangeCaretElement(Element? element)
    {
        if (element == _caretElement)
        {
            return false;
        }

        var previous = _caretElement;
        _caretElement = element;
        var hasNewLook = CutsLines(previous) | CutsLines(element);
        _isTreeOutdated |= hasNewLook;
        return hasNewLook;

        // Such a block needs another box.
        static bool CutsLines(Element? block)
        {
            if (block?.RenderingData is not ElementStyle { Style: { HasEllipsis: true, HasClippedOverflow: true } })
            {
                return false;
            }

            ElementStyle.InvalidateLayout(block);
            return true;
        }
    }

    // The next layout creates all boxes again, for example because an image has arrived.
    public void InvalidateBoxes()
    {
        _tree = null;
    }

    // Whether the document or its styles have changed since the last layout. This brings the styles
    // up to date.
    public bool IsOutdated(CancellationToken cancellationToken)
    {
        Images.CancellationToken = cancellationToken;
        FindChanges(cancellationToken);
        return _tree is null || _isTreeOutdated;
    }

    // The boxes of an SVG file whose elements another page uses. They never need a layout.
    public LayoutTree CreateTree(CancellationToken cancellationToken)
    {
        Images.CancellationToken = cancellationToken;
        UpdateStyles(cancellationToken);
        var tree = new LayoutTree(Styles, DocumentFonts.Provider, Images, cancellationToken) { IsImage = true };
        Configure(tree);
        return tree;
    }

    // Finds the SVG images of a finished layout.
    protected abstract SvgScene CreateScene(LayoutTree tree, BoxFragment root);

    protected abstract FloatShapeFactory CreateFloatShapes();

    protected ImageSourceSelector CreateSelector(StyleEnvironment environment)
    {
        return new ImageSourceSelector(environment, _parserContext, _imageFormats);
    }

    // Uses another size of the window, another zoom, other colors or other fonts. The fonts already
    // have the new environment.
    protected void ChangeEnvironment(StyleEnvironment environment, bool needsNewBoxes)
    {
        if (needsNewBoxes)
        {
            _tree = null;
        }

        Styles.ChangeEnvironment(DocumentFonts.Environment);
        Images.Selector = CreateSelector(environment);
        _isTreeOutdated |= _tree?.InvalidateAdaptiveImages() is true;
    }

    // Lays out the current state of the document in a window with this size. If the user cannot
    // scroll the window, the second size is that of the visible part. Both are in pixels of the
    // screen. With the last page, boxes that are far from the visible part can keep their layout
    // from there, so that the result is not complete.
    protected LaidOutPage Layout(PhysicalSize window, PhysicalSize visibleSize, CancellationToken cancellationToken, BoxFragment? lastPage = null)
    {
        Images.CancellationToken = cancellationToken;
        LayoutTree tree;
        BoxFragment root;
        SvgScene shapes;
        var passCount = 0;
        PhysicalRect? visibleArea = Styles.Animations.Clock is null
            ? null
            : VisibleArea ?? new PhysicalRect(default, visibleSize);
        Styles.StartFrame();
        try
        {
            do
            {
                tree = UpdateTree(cancellationToken);
                tree.VisibleArea = visibleArea;
                tree.WindowPosition = FindWindowPosition();
                tree.ScrollbarPointer = ScrollbarPointer;
                FindDistantBoxes(tree, lastPage, VisibleArea ?? new PhysicalRect(default, visibleSize));
                root = tree.Layout(window, cancellationToken);
                shapes = CreateScene(tree, root);
                passCount++;
            }
            while (NeedsLayout(tree, shapes, ScrollMarks, passCount));
        }
        finally
        {
            Styles.FinishFrame();
            ScrollMarks.FinishFrame();
        }

        _positions.FinishFrame();
        ScrollPositions.FinishFrame();
        return new LaidOutPage(tree, root, shapes);
    }

    // The style sheets define the fonts, and the fonts have an influence on the styles. So the
    // styles are computed again after a change of the fonts.
    protected StyleChange UpdateStyles(CancellationToken cancellationToken)
    {
        var change = Styles.Update(cancellationToken);
        if (!DocumentFonts.Update(Styles.Definitions))
        {
            return change;
        }

        _tree = null;
        Styles.ChangeEnvironment(DocumentFonts.Environment);
        Styles.Update(cancellationToken);
        return StyleChange.Layout;
    }

    // Whether styles depend on the size of a container that has another size since the last layout.
    // The size of a container never depends on its content, so each pass finishes at least one more
    // level of containers. Animations can also depend on the scroll position and on the size of the
    // page, and so do scroll marks. The shapes are those of the last layout.
    protected bool NeedsLayout(LayoutTree tree, SvgScene shapes, ScrollMarkStore marks, int passCount)
    {
        tree.CreateShapeMeasurer = box => SvgShapeMeasurer.Create(box, shapes);
        return passCount < _limits.MaximumLayoutPassCount
            && (AnchoredStyles.Update(tree) | ContainerMeasurer.Update(tree) | TimelineMeasurer.Update(tree) | ScrollMarkUpdater.Update(tree, marks));
    }

    protected void Configure(LayoutTree tree)
    {
        tree.MeasureOverflow = PageMeasurer.Measure;
        tree.MeasureContentArea = PageMeasurer.MeasureContentArea;
        tree.FloatShapes = CreateFloatShapes();
        tree.Transforms = BoxTransforms.Instance;
        tree.MaximumColumnCount = _limits.MaximumColumnCount;
        tree.MaximumPositionCount = _limits.MaximumPositionCount;
    }

    // The next layout contains the whole page if the last one is null, or if all boxes are new.
    private static void FindDistantBoxes(LayoutTree tree, BoxFragment? lastPage, PhysicalRect visibleArea)
    {
        if (lastPage?.Node.Tree == tree && !tree.HasOrthogonalRoots)
        {
            tree.DistantBoxes.Find(lastPage, visibleArea);
        }
        else
        {
            tree.DistantBoxes.Clear();
        }
    }

    // Something else can be visible above the page, but the window of the page never starts before
    // it.
    private PhysicalOffset FindWindowPosition()
    {
        var position = VisibleArea?.Offset ?? default;
        return new PhysicalOffset(LayoutUnit.Max(position.Left, LayoutUnit.Zero), LayoutUnit.Max(position.Top, LayoutUnit.Zero));
    }

    // Remembers whether the boxes are still right for the current state of the document.
    private void FindChanges(CancellationToken cancellationToken)
    {
        if (UpdateStyles(cancellationToken) is not StyleChange.None || _document.ChangeCount != _changeCount)
        {
            _isTreeOutdated = true;
        }

        _changeCount = _document.ChangeCount;
    }

    // The boxes for the current state of the document
    private LayoutTree UpdateTree(CancellationToken cancellationToken)
    {
        FindChanges(cancellationToken);
        if (_tree is null)
        {
            _tree = new LayoutTree(Styles, DocumentFonts.Provider, Images, cancellationToken, keepsBoxes: true, texts: Texts)
            {
                Positions = _positions,
                ScrollPositions = ScrollPositions,
                ScrollbarKind = ScrollbarKind,
                CaretElement = _caretElement,
            };
            Configure(_tree);
        }
        else if (_isTreeOutdated)
        {
            _tree.CaretElement = _caretElement;
            _tree.Update(cancellationToken);
        }

        _isTreeOutdated = false;
        return _tree;
    }
}
