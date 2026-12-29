using Std.Html.Css;
using Std.Html.Layout.Boxes;
using Std.Html.Painting.Fonts;
using Std.Html.Parsing;
using Std.Html.Style;

namespace Std.Html.Painting.Pages;

// The limits for all stages from the styles to the drawing. The host can change each of them.
internal sealed class RenderingLimits
{
    // About 400 megabytes for a single image
    public const long DefaultMaximumPixelCount = 100_000_000;

    // Every element "use" can double the number of shapes, so a small image could contain billions of them.
    public const int DefaultMaximumShapeCount = 200_000;

    // Skia draws nested images with a recursion, which would need too much of the stack at some depth.
    public const int DefaultMaximumImageDepth = 50;

    // The same for filters that use each other
    public const int DefaultMaximumFilterDepth = 100;

    // The time and the memory for the rules between the cells of a grid are proportional to their number.
    public const long DefaultMaximumRuledCellCount = 1_000_000;

    // The same limit as in Chrome
    public const long DefaultMaximumFontSize = 128 * 1024 * 1024;

    // A design with all weights in both slants has 18 of them.
    public const int DefaultMaximumFontVariantCount = 100;

    public const int DefaultMaximumColumnCount = LayoutTree.DefaultMaximumColumnCount;

    // The time for sorting planes in space can grow with the square of their number.
    public const int DefaultMaximumPlaneCount = 1000;

    // Usually, a second layout is enough for styles that depend on the size of an element.
    public const int DefaultMaximumLayoutPassCount = 20;

    public const int DefaultMaximumPositionCount = LayoutTree.DefaultMaximumPositionCount;

    public const int DefaultMaximumCachedTextLength = ShapeCache.DefaultMaximumCharacterCount;

    public static readonly RenderingLimits Default = new();

    public StyleOptions Styles { get; }

    public CssParserOptions StyleSheets { get; }

    public XmlParserOptions SvgFiles { get; }

    // How many pixels a single image can have
    public long MaximumPixelCount { get; }

    // How many shapes the SVG images of a page can have in total. Copies and repetitions count as well.
    public int MaximumShapeCount { get; }

    // How many SVG images and patterns can be inside of each other
    public int MaximumImageDepth { get; }

    // How many steps a filter can have, if each of them uses the one before it
    public int MaximumFilterDepth { get; }

    // How many cells a grid with rules between its rows or columns can have. Each item adds the number of its cells. The rules of larger
    // grids are not visible.
    public long MaximumRuledCellCount { get; }

    // How many bytes a font of a style sheet can have after its decompression
    public long MaximumFontSize { get; }

    // How many combinations of weights, widths and other axes a variable font can have in a document. All others look like the usual one.
    public int MaximumFontVariantCount { get; }

    // How many columns the layout can create for the screen or for one page. The last one contains the rest.
    public int MaximumColumnCount { get; }

    // How many planes a box with "transform-style: preserve-3d" can have, and how often they can cut each other. If there are more, a plane does not
    // cover another one because of its depth.
    public int MaximumPlaneCount { get; }

    // How many layouts there can be for one update of the page. Rules in "@container" depend on sizes from a layout, and their styles need another one.
    public int MaximumLayoutPassCount { get; }

    // How many positions the layout tries out for a box with the property "position-try-fallbacks", including the first one
    public int MaximumPositionCount { get; }

    // How many characters stay in memory together with their glyphs, so that the next layout only needs those that changed
    public int MaximumCachedTextLength { get; }

    public RenderingLimits(
        StyleOptions? styles = null,
        CssParserOptions? styleSheets = null,
        XmlParserOptions? svgFiles = null,
        long maximumPixelCount = DefaultMaximumPixelCount,
        int maximumShapeCount = DefaultMaximumShapeCount,
        int maximumImageDepth = DefaultMaximumImageDepth,
        int maximumFilterDepth = DefaultMaximumFilterDepth,
        long maximumRuledCellCount = DefaultMaximumRuledCellCount,
        long maximumFontSize = DefaultMaximumFontSize,
        int maximumFontVariantCount = DefaultMaximumFontVariantCount,
        int maximumColumnCount = DefaultMaximumColumnCount,
        int maximumPlaneCount = DefaultMaximumPlaneCount,
        int maximumLayoutPassCount = DefaultMaximumLayoutPassCount,
        int maximumPositionCount = DefaultMaximumPositionCount,
        int maximumCachedTextLength = DefaultMaximumCachedTextLength)
    {
        MaximumCachedTextLength = maximumCachedTextLength;
        MaximumPositionCount = maximumPositionCount;
        MaximumLayoutPassCount = maximumLayoutPassCount;
        MaximumPlaneCount = maximumPlaneCount;
        MaximumColumnCount = maximumColumnCount;
        MaximumFontSize = maximumFontSize;
        MaximumFontVariantCount = maximumFontVariantCount;
        MaximumRuledCellCount = maximumRuledCellCount;
        MaximumFilterDepth = maximumFilterDepth;
        MaximumImageDepth = maximumImageDepth;
        Styles = styles ?? StyleOptions.Default;
        StyleSheets = styleSheets ?? CssParserOptions.Default;
        SvgFiles = svgFiles ?? new XmlParserOptions();
        MaximumPixelCount = maximumPixelCount;
        MaximumShapeCount = maximumShapeCount;
    }
}
