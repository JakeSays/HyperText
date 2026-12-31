using System;
using HyperText.Css;
using HyperText.Layout;
using HyperText.Layout.Pagination;
using HyperText.Parsing;
using HyperText.Style;

namespace HyperText.Painting;

/// <summary>
/// Protects an application from documents that would need too much time or memory. The defaults are
/// far beyond every usual document.
/// </summary>
public class RenderingLimits
{
    internal const long DefaultMaximumPixelCount = LayoutLimits.DefaultMaximumPixelCount;

    internal const int DefaultMaximumShapeCount = LayoutLimits.DefaultMaximumShapeCount;

    internal const int DefaultMaximumImageDepth = LayoutLimits.DefaultMaximumImageDepth;

    // Filters that use each other need a recursion, which would need too much of the stack at some
    // depth.
    internal const int DefaultMaximumFilterDepth = 100;

    internal const long DefaultMaximumRuledCellCount = LayoutLimits.DefaultMaximumRuledCellCount;

    internal const long DefaultMaximumFontSize = LayoutLimits.DefaultMaximumFontSize;

    internal const int DefaultMaximumFontVariantCount = LayoutLimits.DefaultMaximumFontVariantCount;

    internal const int DefaultMaximumColumnCount = LayoutLimits.DefaultMaximumColumnCount;

    internal const int DefaultMaximumPlaneCount = LayoutLimits.DefaultMaximumPlaneCount;

    internal const int DefaultMaximumLayoutPassCount = LayoutLimits.DefaultMaximumLayoutPassCount;

    internal const int DefaultMaximumPositionCount = LayoutLimits.DefaultMaximumPositionCount;

    internal const int DefaultMaximumCachedTextLength = LayoutLimits.DefaultMaximumCachedTextLength;

    internal const int DefaultMaximumPageCount = PaperSettings.DefaultMaximumPageCount;

    /// <summary>The limits with their default values.</summary>
    public static RenderingLimits Default { get; } = new();

    /// <summary>The limits of the HTML parser, such as the number of elements.</summary>
    public HtmlParserOptions Parser { get; }

    /// <summary>The limits of the parser for style sheets.</summary>
    public CssParserOptions StyleSheets { get; }

    /// <summary>The limits for the computation of styles.</summary>
    public StyleOptions Styles { get; }

    /// <summary>
    /// The number of pixels that a single image can have. The default is 100 million. Larger images
    /// count as missing.
    /// </summary>
    public long MaximumImagePixelCount { get; }

    /// <summary>The limits of the parser for SVG files that a document uses as images.</summary>
    public XmlParserOptions SvgFiles { get; }

    /// <summary>
    /// The number of shapes that the SVG images of a document can have. The default is 200,000.
    /// Images can repeat their shapes, so a few lines are enough for billions of them. Everything
    /// beyond the limit is left out.
    /// </summary>
    public int MaximumSvgShapeCount { get; }

    /// <summary>
    /// How many SVG images and patterns can be inside of each other. The default is 50. Much larger
    /// values can need more stack than a thread has.
    /// </summary>
    public int MaximumSvgImageDepth { get; }

    /// <summary>
    /// How many steps an SVG filter can have, if each of them uses the one before it. The default
    /// is 100. Longer filters do not have an effect. Much larger values can need more stack than a
    /// thread has.
    /// </summary>
    public int MaximumFilterDepth { get; }

    /// <summary>
    /// How many cells a CSS grid can have if there are lines between its rows or columns. The
    /// default is 1 million, and every item in the grid adds the number of cells that it covers.
    /// The lines of larger grids are not visible.
    /// </summary>
    public long MaximumRuledCellCount { get; }

    /// <summary>
    /// How long the preparation of a document can last before it stops. The default is 30 seconds.
    /// This happens in the background, so the application stays usable.
    /// </summary>
    public TimeSpan MaximumLoadTime { get; }

    /// <summary>
    /// How many pages a document can have for printing. The default is 1,000. A single element with
    /// a huge height would be enough for millions of them. The rest of the document is missing
    /// beyond the limit.
    /// </summary>
    public int MaximumPageCount { get; }

    /// <summary>
    /// How many bytes a font of a style sheet can have. The default is 128 MB. The size is that
    /// after the decompression, which can be much larger than the file. Larger fonts count as
    /// missing.
    /// </summary>
    public long MaximumFontSize { get; }

    /// <summary>
    /// How many combinations of weight, width and other settings a variable font can have in a
    /// document. The default is 100. Each of them is a font of its own in the memory. All text
    /// beyond the limit has the usual look of the font.
    /// </summary>
    public int MaximumFontVariantCount { get; }

    /// <summary>
    /// How many columns a document can have in total, or a single page of it for printing. The
    /// default is 20,000. Columns that need a second layout with another height count again, and a
    /// few lines with columns inside of others can cause billions of these. The last column
    /// contains everything beyond the limit.
    /// </summary>
    public int MaximumColumnCount { get; }

    /// <summary>
    /// How many planes a box with <c>transform-style: preserve-3d</c> can have, and how often they
    /// can cut each other. The default is 1,000. If there are more, they appear in the order of the
    /// document, and planes that are farther away can cover others.
    /// </summary>
    public int MaximumPlaneCount { get; }

    /// <summary>
    /// How many layouts a document can need for a single update. The default is 20. Styles in
    /// <c>@container</c> rules depend on the size of other elements, so they need a second layout,
    /// or more if such elements are inside of each other. Beyond the limit, the innermost elements
    /// have the wrong styles.
    /// </summary>
    public int MaximumLayoutPassCount { get; }

    /// <summary>
    /// How many positions the layout tries out for a box with the property
    /// <c>position-try-fallbacks</c>, including the first one. The default is 6, as in Chrome. If
    /// the box does not fit anywhere, it stays in its first position.
    /// </summary>
    public int MaximumPositionCount { get; }

    /// <summary>
    /// How many characters stay in memory together with their glyphs after the first change of a
    /// document, so that the next change only needs those that are new. The default is 2 million. A
    /// smaller number needs less memory for very long documents, and a larger one less time.
    /// </summary>
    public int MaximumCachedTextLength { get; }

    // The same limits for the layout, which does not know anything about drawing
    internal LayoutLimits LayoutLimits { get; }

    /// <summary>Creates limits. Every value that is missing has its default.</summary>
    /// <param name="parser">The limits of the HTML parser.</param>
    /// <param name="styleSheets">The limits of the parser for style sheets.</param>
    /// <param name="styles">The limits for the computation of styles.</param>
    /// <param name="maximumImagePixelCount">
    /// The number of pixels that a single image can have.
    /// </param>
    /// <param name="maximumLoadTime">How long the preparation of a document can last.</param>
    /// <param name="svgFiles">The limits of the parser for SVG files.</param>
    /// <param name="maximumSvgShapeCount">
    /// The number of shapes that the SVG images of a document can have.
    /// </param>
    /// <param name="maximumSvgImageDepth">
    /// How many SVG images and patterns can be inside of each other.
    /// </param>
    /// <param name="maximumFilterDepth">How many steps an SVG filter can have.</param>
    /// <param name="maximumRuledCellCount">
    /// How many cells a CSS grid with lines between them can have.
    /// </param>
    /// <param name="maximumPageCount">How many pages a document can have for printing.</param>
    /// <param name="maximumFontSize">
    /// How many bytes a font of a style sheet can have after its decompression.
    /// </param>
    /// <param name="maximumFontVariantCount">
    /// How many combinations of settings a variable font can have in a document.
    /// </param>
    /// <param name="maximumColumnCount">How many columns a document can have.</param>
    /// <param name="maximumPlaneCount">How many planes a box can have in space.</param>
    /// <param name="maximumLayoutPassCount">
    /// How many layouts a document can need for a single update.
    /// </param>
    /// <param name="maximumPositionCount">
    /// How many positions the layout tries out for a box beside another one.
    /// </param>
    /// <param name="maximumCachedTextLength">
    /// How many characters stay in memory together with their glyphs.
    /// </param>
    public RenderingLimits(
        HtmlParserOptions? parser = null,
        CssParserOptions? styleSheets = null,
        StyleOptions? styles = null,
        long maximumImagePixelCount = DefaultMaximumPixelCount,
        TimeSpan? maximumLoadTime = null,
        XmlParserOptions? svgFiles = null,
        int maximumSvgShapeCount = DefaultMaximumShapeCount,
        int maximumSvgImageDepth = DefaultMaximumImageDepth,
        int maximumFilterDepth = DefaultMaximumFilterDepth,
        long maximumRuledCellCount = DefaultMaximumRuledCellCount,
        int maximumPageCount = DefaultMaximumPageCount,
        long maximumFontSize = DefaultMaximumFontSize,
        int maximumFontVariantCount = DefaultMaximumFontVariantCount,
        int maximumColumnCount = DefaultMaximumColumnCount,
        int maximumPlaneCount = DefaultMaximumPlaneCount,
        int maximumLayoutPassCount = DefaultMaximumLayoutPassCount,
        int maximumPositionCount = DefaultMaximumPositionCount,
        int maximumCachedTextLength = DefaultMaximumCachedTextLength)
    {
        const int DefaultSeconds = 30;
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumPositionCount);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumLayoutPassCount);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumPageCount);
        Parser = parser ?? new HtmlParserOptions();
        StyleSheets = styleSheets ?? CssParserOptions.Default;
        Styles = styles ?? StyleOptions.Default;
        SvgFiles = svgFiles ?? new XmlParserOptions();
        MaximumImagePixelCount = maximumImagePixelCount;
        MaximumLoadTime = maximumLoadTime ?? TimeSpan.FromSeconds(DefaultSeconds);
        MaximumSvgShapeCount = maximumSvgShapeCount;
        MaximumSvgImageDepth = maximumSvgImageDepth;
        MaximumFilterDepth = maximumFilterDepth;
        MaximumRuledCellCount = maximumRuledCellCount;
        MaximumPageCount = maximumPageCount;
        MaximumFontSize = maximumFontSize;
        MaximumFontVariantCount = maximumFontVariantCount;
        MaximumColumnCount = maximumColumnCount;
        MaximumPlaneCount = maximumPlaneCount;
        MaximumLayoutPassCount = maximumLayoutPassCount;
        MaximumPositionCount = maximumPositionCount;
        MaximumCachedTextLength = maximumCachedTextLength;
        LayoutLimits = new LayoutLimits(
            StyleSheets,
            Styles,
            SvgFiles,
            maximumImagePixelCount,
            maximumSvgShapeCount,
            maximumSvgImageDepth,
            maximumRuledCellCount,
            maximumFontSize,
            maximumFontVariantCount,
            maximumColumnCount,
            maximumPlaneCount,
            maximumLayoutPassCount,
            maximumPositionCount,
            maximumCachedTextLength);
    }
}
