using System.Collections.Generic;
using System.Collections.Immutable;
using System.Drawing;
using System.Numerics;
using HyperText.Dom;
using HyperText.Layout.Geometry;
using HyperText.Layout.Layers;
using HyperText.Layout.Pages;
using HyperText.Layout.Positions;

namespace HyperText.Layout.Placements;

/// <summary>
/// The places of everything on a page, as the result of <see cref="LayoutEngine.Layout" />.
/// </summary>
/// <remarks>
/// <para>
/// All lengths are CSS pixels, and all places contain the position of the rectangle for the layout.
/// There are two ways through the result: <see cref="Root" /> leads to all boxes in the order of
/// the document, and <see cref="DrawingOrder" /> is a flat list of everything that is visible.
/// </para>
/// <para>
/// The object never changes. It stays valid after changes of the document, after other layouts, and
/// after the end of the engine. Any thread can read it.
/// </para>
/// </remarks>
public sealed class PageLayout
{
    private readonly Dictionary<Element, ImmutableArray<BoxPlacement>> _boxes = [];
    private readonly Dictionary<Element, RectangleF> _bounds = [];

    // The shapes in elements that others refer to
    private readonly Dictionary<Element, ImmutableArray<DrawingItem>> _contents;

    /// <summary>The rectangle for the layout.</summary>
    public RectangleF Area { get; }

    /// <summary>
    /// The area of the whole content, which starts at the corner of <see cref="Area" />. It can be
    /// larger or smaller than the rectangle. It contains everything that a user could scroll to, so
    /// nothing on the left of the page or above it belongs to it.
    /// </summary>
    public RectangleF ContentBounds { get; }

    /// <summary>
    /// The color that browsers display behind the document, where neither the document nor one of
    /// its elements has a background. It is white, or a dark color if the document has a design for
    /// dark colors and uses it. The text is a color of CSS such as <c>rgb(255, 255, 255)</c>.
    /// </summary>
    public string CanvasColor { get; }

    /// <summary>The box of the window. It contains the box of the root element.</summary>
    public BoxPlacement Root { get; }

    /// <summary>
    /// Everything that is visible, from the lowest item to the highest one. An application that
    /// draws one item after the other gets the same picture as a browser.
    /// </summary>
    public ImmutableArray<DrawingItem> DrawingOrder { get; }

    private PageLayout(
        RectangleF area,
        RectangleF contentBounds,
        string canvasColor,
        BoxPlacement root,
        ImmutableArray<DrawingItem> drawingOrder,
        Dictionary<Element, ImmutableArray<DrawingItem>> contents)
    {
        Area = area;
        ContentBounds = contentBounds;
        CanvasColor = canvasColor;
        Root = root;
        DrawingOrder = drawingOrder;
        _contents = contents;
    }

    /// <summary>
    /// Finds all boxes of an element. An element in a text has a box for each of its lines, and a
    /// box in columns has one for each column.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>
    /// The boxes in the order of the page. The list is empty if the element does not have a box,
    /// for example because of <c>display: none</c>, and for the shapes in SVG images.
    /// </returns>
    public ImmutableArray<BoxPlacement> FindBoxes(Element element)
    {
        return _boxes.TryGetValue(element, out var boxes)
            ? boxes
            : [];
    }

    /// <summary>
    /// Finds the place of an element, like <c>getBoundingClientRect</c> in browsers.
    /// </summary>
    /// <param name="element">
    /// The element. Its place contains its padding and its border, but not its margin.
    /// </param>
    /// <returns>
    /// The smallest rectangle around the element after all transformations. It is null if the
    /// element does not have a box or a shape.
    /// </returns>
    public RectangleF? FindBounds(Element element)
    {
        return _bounds.TryGetValue(element, out var bounds)
            ? bounds
            : null;
    }

    /// <summary>
    /// Finds the content of an SVG element that others refer to: a <c>pattern</c>, a <c>mask</c> or
    /// a <c>clipPath</c>. Such an element is not in <see cref="DrawingOrder" /> itself.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>
    /// Everything in the element, in the order of drawing. The coordinates are those of the
    /// element, so they do not contain the position of the rectangle. The list is empty for all
    /// other elements, and for those that contain a reference to themselves.
    /// </returns>
    public ImmutableArray<DrawingItem> FindContent(Element element)
    {
        return _contents.TryGetValue(element, out var content)
            ? content
            : [];
    }

    // The window has pixels of the screen, and the area has CSS pixels.
    internal static PageLayout Create(LaidOutPage page, PhysicalSize window, RectangleF area, float pixelRatio, LayoutLimits limits)
    {
        var units = new PlacementUnits(1 / pixelRatio, new Vector2(area.X, area.Y));
        var space = new PlacementSpace(units, null);
        var factory = new PlacementFactory(page.Tree.Fonts);
        var size = PageMeasurer.Measure(page.Root);
        var root = factory.Add(page.Root, default, space);
        var backgroundSize = new PhysicalSize(LayoutUnit.Max(window.Width, size.Width), LayoutUnit.Max(window.Height, size.Height));
        var drawingOrder = DrawingOrderBuilder.Create(page.Shapes, page.Root, factory, space, limits, backgroundSize);
        var contents = DrawingOrderBuilder.CreateContents(page.Shapes, factory, limits);
        factory.RemoveItems();
        var canvasColor = DocumentCanvas.FindColor(page.Tree.Document).ToString();
        var result = new PageLayout(area, units.ConvertRect(new PhysicalRect(default, size)), canvasColor, root, drawingOrder, contents);
        foreach (var (element, boxes) in factory.ElementBoxes)
        {
            result._boxes.Add(element, [.. boxes]);
        }

        var text = PageText.Create(page.Tree, page.Root, page.Shapes.FindTextBlocks);
        foreach (var (element, bounds) in new PagePlaces(page.Tree, page.Root, page.Shapes, text).FindAllBounds())
        {
            result._bounds.Add(element, units.ConvertRect(bounds));
        }

        return result;
    }
}
