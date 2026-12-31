using System;
using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Parsing;
using HyperText.Style;

namespace HyperText.Layout;

/// <summary>
/// Protects an application from documents whose layout would need too much time or memory. The
/// defaults are far beyond every usual document.
/// </summary>
public sealed class LayoutLimits
{
    // About 400 megabytes for a single image
    internal const long DefaultMaximumPixelCount = 100_000_000;

    // Every element "use" can double the number of shapes, so a small image could contain billions
    // of them.
    internal const int DefaultMaximumShapeCount = 200_000;

    // SVG images inside of each other need a recursion, which would need too much of the stack at
    // some depth.
    internal const int DefaultMaximumImageDepth = 50;

    // The time and the memory for the rules between the cells of a grid are proportional to their
    // number.
    internal const long DefaultMaximumRuledCellCount = 1_000_000;

    // A compressed font can contain much more than its file.
    internal const long DefaultMaximumFontSize = 128 * 1024 * 1024;

    internal const int DefaultMaximumFontVariantCount = 100;

    internal const int DefaultMaximumColumnCount = LayoutTree.DefaultMaximumColumnCount;

    // The time for sorting planes in space can grow with the square of their number.
    internal const int DefaultMaximumPlaneCount = 1000;

    // Usually, a second layout is enough for styles that depend on the size of an element.
    internal const int DefaultMaximumLayoutPassCount = 20;

    internal const int DefaultMaximumPositionCount = LayoutTree.DefaultMaximumPositionCount;

    internal const int DefaultMaximumCachedTextLength = 2_000_000;

    /// <summary>The limits with their default values.</summary>
    public static LayoutLimits Default { get; } = new();

    /// <summary>The limits of the parser for style sheets.</summary>
    public CssParserOptions StyleSheets { get; }

    /// <summary>The limits for the computation of styles.</summary>
    public StyleOptions Styles { get; }

    /// <summary>The limits of the parser for SVG files that a document uses as images.</summary>
    public XmlParserOptions SvgFiles { get; }

    /// <summary>
    /// The number of pixels that a single image can have. The default is 100 million. Larger images
    /// count as missing. The limit also applies to the area of a shape for <c>shape-outside</c>.
    /// </summary>
    public long MaximumImagePixelCount { get; }

    /// <summary>
    /// The number of shapes that the SVG images of a document can have. The default is 200,000.
    /// Images can repeat their shapes, so a few lines are enough for billions of them. Everything
    /// beyond the limit is left out.
    /// </summary>
    public int MaximumSvgShapeCount { get; }

    /// <summary>
    /// How many SVG images can be inside of each other. The default is 50. Much larger values can
    /// need more stack than a thread has.
    /// </summary>
    public int MaximumSvgImageDepth { get; }

    /// <summary>
    /// How many cells a CSS grid can have if there are lines between its rows or columns. The
    /// default is 1 million, and every item in the grid adds the number of cells that it covers.
    /// The lines of larger grids are left out.
    /// </summary>
    public long MaximumRuledCellCount { get; }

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
    /// How many columns a document can have in total. The default is 20,000. Columns that need a
    /// second layout with another height count again, and a few lines with columns inside of others
    /// can cause billions of these. The last column contains everything beyond the limit.
    /// </summary>
    public int MaximumColumnCount { get; }

    /// <summary>
    /// How many planes a box with <c>transform-style: preserve-3d</c> can have, and how often they
    /// can cut each other. The default is 1,000. If there are more, they have the order of the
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

    /// <summary>Creates limits. Every value that is missing has its default.</summary>
    /// <param name="styleSheets">The limits of the parser for style sheets.</param>
    /// <param name="styles">The limits for the computation of styles.</param>
    /// <param name="svgFiles">The limits of the parser for SVG files.</param>
    /// <param name="maximumImagePixelCount">
    /// The number of pixels that a single image can have.
    /// </param>
    /// <param name="maximumSvgShapeCount">
    /// The number of shapes that the SVG images of a document can have.
    /// </param>
    /// <param name="maximumSvgImageDepth">How many SVG images can be inside of each other.</param>
    /// <param name="maximumRuledCellCount">
    /// How many cells a CSS grid with lines between them can have.
    /// </param>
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
    /// <exception cref="ArgumentOutOfRangeException">
    /// The number of layouts or of positions is not larger than zero.
    /// </exception>
    public LayoutLimits(
        CssParserOptions? styleSheets = null,
        StyleOptions? styles = null,
        XmlParserOptions? svgFiles = null,
        long maximumImagePixelCount = DefaultMaximumPixelCount,
        int maximumSvgShapeCount = DefaultMaximumShapeCount,
        int maximumSvgImageDepth = DefaultMaximumImageDepth,
        long maximumRuledCellCount = DefaultMaximumRuledCellCount,
        long maximumFontSize = DefaultMaximumFontSize,
        int maximumFontVariantCount = DefaultMaximumFontVariantCount,
        int maximumColumnCount = DefaultMaximumColumnCount,
        int maximumPlaneCount = DefaultMaximumPlaneCount,
        int maximumLayoutPassCount = DefaultMaximumLayoutPassCount,
        int maximumPositionCount = DefaultMaximumPositionCount,
        int maximumCachedTextLength = DefaultMaximumCachedTextLength)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumPositionCount);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumLayoutPassCount);
        StyleSheets = styleSheets ?? CssParserOptions.Default;
        Styles = styles ?? StyleOptions.Default;
        SvgFiles = svgFiles ?? new XmlParserOptions();
        MaximumImagePixelCount = maximumImagePixelCount;
        MaximumSvgShapeCount = maximumSvgShapeCount;
        MaximumSvgImageDepth = maximumSvgImageDepth;
        MaximumRuledCellCount = maximumRuledCellCount;
        MaximumFontSize = maximumFontSize;
        MaximumFontVariantCount = maximumFontVariantCount;
        MaximumColumnCount = maximumColumnCount;
        MaximumPlaneCount = maximumPlaneCount;
        MaximumLayoutPassCount = maximumLayoutPassCount;
        MaximumPositionCount = maximumPositionCount;
        MaximumCachedTextLength = maximumCachedTextLength;
    }
}
