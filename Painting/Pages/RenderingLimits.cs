using Std.Html.Css;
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

    public RenderingLimits(
        StyleOptions? styles = null,
        CssParserOptions? styleSheets = null,
        XmlParserOptions? svgFiles = null,
        long maximumPixelCount = DefaultMaximumPixelCount,
        int maximumShapeCount = DefaultMaximumShapeCount,
        int maximumImageDepth = DefaultMaximumImageDepth,
        int maximumFilterDepth = DefaultMaximumFilterDepth,
        long maximumRuledCellCount = DefaultMaximumRuledCellCount)
    {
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
