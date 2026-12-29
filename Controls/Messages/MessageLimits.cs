using System;
using Std.Html.Css;
using Std.Html.Dom;
using Std.Html.Editing.Commands;
using Std.Html.Editing.History;
using Std.Html.Editing.Spelling;
using Std.Html.Layout.Pagination;
using Std.Html.Painting.Pages;
using Std.Html.Parsing;
using Std.Html.Style;

namespace Std.Html.Controls.Messages;

/// <summary>
/// Protects the host from messages that would need too much time or memory. The defaults are far beyond every usual message.
/// </summary>
public sealed class MessageLimits
{
    private const int DefaultMaximumPasteSize = 20_000_000;

    /// <summary>The limits with their default values.</summary>
    public static MessageLimits Default { get; } = new();

    /// <summary>
    /// The limits of the HTML parser, such as the number of elements. The largest depth of the tree also applies to the editor: a command
    /// that would put a list, a quote or a table into a deeper place cannot run.
    /// </summary>
    public HtmlParserOptions Parser { get; }

    /// <summary>The limits of the parser for style sheets.</summary>
    public CssParserOptions StyleSheets { get; }

    /// <summary>The limits for the computation of styles.</summary>
    public StyleOptions Styles { get; }

    /// <summary>
    /// The number of pixels that a single image can have. The default is 100 million. The control treats larger images as
    /// missing.
    /// </summary>
    public long MaximumImagePixelCount { get; }

    /// <summary>The limits of the parser for SVG files that a message uses as images.</summary>
    public XmlParserOptions SvgFiles { get; }

    /// <summary>
    /// The number of shapes that the SVG images of a message can have. The default is 200,000. Images can repeat their shapes, so
    /// a few lines are enough for billions of them. The control leaves out everything beyond the limit.
    /// </summary>
    public int MaximumSvgShapeCount { get; }

    /// <summary>
    /// How many SVG images and patterns can be inside of each other. The default is 50. Much larger values can need more stack than
    /// a thread has.
    /// </summary>
    public int MaximumSvgImageDepth { get; }

    /// <summary>
    /// How many steps an SVG filter can have, if each of them uses the one before it. The default is 100. The control ignores
    /// longer filters. Much larger values can need more stack than a thread has.
    /// </summary>
    public int MaximumFilterDepth { get; }

    /// <summary>
    /// How many cells a CSS grid can have if there are lines between its rows or columns. The default is 1 million, and every item in the
    /// grid adds the number of cells that it covers. The control does not draw the lines of larger grids.
    /// </summary>
    public long MaximumRuledCellCount { get; }

    /// <summary>
    /// How long the preparation of a message can last before the control stops it. The default is 30 seconds. This happens in the
    /// background, so the application stays usable.
    /// </summary>
    public TimeSpan MaximumLoadTime { get; }

    /// <summary>
    /// How many bytes of HTML the editor inserts from the clipboard. The default is 20 million. Of larger content, the editor only
    /// inserts the plain text. When copying, the files of pictures are left out if the HTML would be larger with them.
    /// </summary>
    public int MaximumPasteSize { get; }

    /// <summary>
    /// How many quotes can be inside of each other when the editor turns a message into plain text. The default is 50. Further signs
    /// for quotes remain a part of the text.
    /// </summary>
    public int MaximumQuoteLevel { get; }

    /// <summary>
    /// How many bytes the editor uses for the changes that the user can undo. The default is 50 million, which is an estimate and does
    /// not include pictures. Beyond it, the user cannot undo the oldest changes anymore. The last change always stays.
    /// </summary>
    public long MaximumHistorySize { get; }

    /// <summary>
    /// How many pages a message can have for printing. The default is 1,000. A single element with a huge height would be enough for millions of
    /// them. The rest of the message is missing beyond the limit.
    /// </summary>
    public int MaximumPageCount { get; }

    /// <summary>
    /// How many bytes a font of a style sheet can have. The default is 128 MB. The size is that after the decompression, which can be much larger
    /// than the file. The control treats larger fonts as missing.
    /// </summary>
    public long MaximumFontSize { get; }

    /// <summary>
    /// How many combinations of weight, width and other settings a variable font can have in a message. The default is 100. Each of them is a
    /// font of its own in the memory. All text beyond the limit has the usual look of the font.
    /// </summary>
    public int MaximumFontVariantCount { get; }

    /// <summary>
    /// How many columns a message can have in total, or a single page of it for printing. The default is 20,000. Columns that need a second
    /// layout with another height count again, and a few lines with columns inside of others can cause billions of these. The last column
    /// contains everything beyond the limit.
    /// </summary>
    public int MaximumColumnCount { get; }

    /// <summary>
    /// How many planes a box with <c>transform-style: preserve-3d</c> can have, and how often they can cut each other. The default is 1,000. If there
    /// are more, the control draws them in the order of the document, and planes that are farther away can cover others.
    /// </summary>
    public int MaximumPlaneCount { get; }

    /// <summary>
    /// How often the control can lay out a message for a single update. The default is 20. Styles in <c>@container</c> rules depend on the size of
    /// other elements, so they need a second layout, or more if such elements are inside of each other. Beyond the limit, the innermost elements
    /// have the wrong styles.
    /// </summary>
    public int MaximumLayoutPassCount { get; }

    /// <summary>
    /// How many positions the control tries out for a box with the property <c>position-try-fallbacks</c>, including the first one. The default is 6, as
    /// in Chrome. If the box does not fit anywhere, it stays in its first position.
    /// </summary>
    public int MaximumPositionCount { get; }

    /// <summary>
    /// How many groups and sets can be inside of each other in the <c>pattern</c> attribute of a form field. The default is 100. A pattern beyond
    /// that allows every value. Much larger values can need more stack than a thread has.
    /// </summary>
    public int MaximumPatternDepth { get; }

    /// <summary>
    /// How long the comparison of a value with a <c>pattern</c> attribute can last. The default is one second. A short pattern is enough to keep the
    /// comparison busy for years. A pattern that needs longer allows every value.
    /// </summary>
    public TimeSpan MaximumPatternTime { get; }

    /// <summary>
    /// How many characters stay in memory together with their glyphs after the first change of a message, so that the next change only needs those that
    /// are new. The default is 2 million. A smaller number needs less memory for very long messages, and a larger one less time.
    /// </summary>
    public int MaximumCachedTextLength { get; }

    /// <summary>
    /// How many different words stay in memory together with the result of their check for mistakes. The default is 100,000. A smaller number needs less
    /// memory for messages with very many different words, and a larger one less time.
    /// </summary>
    public int MaximumCachedWordCount { get; }

    /// <summary>Creates limits. Every value that is missing has its default.</summary>
    /// <param name="parser">The limits of the HTML parser.</param>
    /// <param name="styleSheets">The limits of the parser for style sheets.</param>
    /// <param name="styles">The limits for the computation of styles.</param>
    /// <param name="maximumImagePixelCount">The number of pixels that a single image can have.</param>
    /// <param name="maximumLoadTime">How long the control can prepare a message.</param>
    /// <param name="svgFiles">The limits of the parser for SVG files.</param>
    /// <param name="maximumSvgShapeCount">The number of shapes that the SVG images of a message can have.</param>
    /// <param name="maximumSvgImageDepth">How many SVG images and patterns can be inside of each other.</param>
    /// <param name="maximumFilterDepth">How many steps an SVG filter can have.</param>
    /// <param name="maximumPasteSize">How many bytes of HTML the editor inserts from the clipboard.</param>
    /// <param name="maximumQuoteLevel">How many quotes can be inside of each other in a plain text.</param>
    /// <param name="maximumHistorySize">How many bytes the editor uses for the changes that the user can undo.</param>
    /// <param name="maximumRuledCellCount">How many cells a CSS grid with lines between them can have.</param>
    /// <param name="maximumPageCount">How many pages a message can have for printing.</param>
    /// <param name="maximumFontSize">How many bytes a font of a style sheet can have after its decompression.</param>
    /// <param name="maximumFontVariantCount">How many combinations of settings a variable font can have in a message.</param>
    /// <param name="maximumColumnCount">How many columns a message can have.</param>
    /// <param name="maximumPlaneCount">How many planes a box can have in space.</param>
    /// <param name="maximumLayoutPassCount">How often the control can lay out a message for a single update.</param>
    /// <param name="maximumPositionCount">How many positions the control tries out for a box beside another one.</param>
    /// <param name="maximumPatternDepth">How many groups can be inside of each other in the pattern of a form field.</param>
    /// <param name="maximumPatternTime">How long the comparison of a value with a pattern can last.</param>
    /// <param name="maximumCachedTextLength">How many characters stay in memory together with their glyphs.</param>
    /// <param name="maximumCachedWordCount">How many different words stay in memory after the check for mistakes.</param>
    public MessageLimits(
        HtmlParserOptions? parser = null,
        CssParserOptions? styleSheets = null,
        StyleOptions? styles = null,
        long maximumImagePixelCount = RenderingLimits.DefaultMaximumPixelCount,
        TimeSpan? maximumLoadTime = null,
        XmlParserOptions? svgFiles = null,
        int maximumSvgShapeCount = RenderingLimits.DefaultMaximumShapeCount,
        int maximumSvgImageDepth = RenderingLimits.DefaultMaximumImageDepth,
        int maximumFilterDepth = RenderingLimits.DefaultMaximumFilterDepth,
        int maximumPasteSize = DefaultMaximumPasteSize,
        int maximumQuoteLevel = EditOptions.DefaultMaximumQuoteLevel,
        long maximumHistorySize = EditHistory.DefaultMaximumSize,
        long maximumRuledCellCount = RenderingLimits.DefaultMaximumRuledCellCount,
        int maximumPageCount = PaperSettings.DefaultMaximumPageCount,
        long maximumFontSize = RenderingLimits.DefaultMaximumFontSize,
        int maximumFontVariantCount = RenderingLimits.DefaultMaximumFontVariantCount,
        int maximumColumnCount = RenderingLimits.DefaultMaximumColumnCount,
        int maximumPlaneCount = RenderingLimits.DefaultMaximumPlaneCount,
        int maximumLayoutPassCount = RenderingLimits.DefaultMaximumLayoutPassCount,
        int maximumPositionCount = RenderingLimits.DefaultMaximumPositionCount,
        int maximumPatternDepth = DocumentHost.DefaultMaximumPatternDepth,
        TimeSpan? maximumPatternTime = null,
        int maximumCachedTextLength = RenderingLimits.DefaultMaximumCachedTextLength,
        int maximumCachedWordCount = SpellChecker.DefaultMaximumWordCount)
    {
        MaximumCachedTextLength = maximumCachedTextLength;
        MaximumCachedWordCount = maximumCachedWordCount;
        MaximumPatternDepth = maximumPatternDepth;
        MaximumPatternTime = maximumPatternTime ?? DocumentHost.DefaultMaximumPatternTime;
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumPositionCount);
        MaximumPositionCount = maximumPositionCount;
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumLayoutPassCount);
        MaximumLayoutPassCount = maximumLayoutPassCount;
        MaximumPlaneCount = maximumPlaneCount;
        MaximumColumnCount = maximumColumnCount;
        MaximumFontSize = maximumFontSize;
        MaximumFontVariantCount = maximumFontVariantCount;
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumPageCount);
        MaximumPageCount = maximumPageCount;
        const int DefaultSeconds = 30;
        Parser = parser ?? new HtmlParserOptions();
        StyleSheets = styleSheets ?? CssParserOptions.Default;
        Styles = styles ?? StyleOptions.Default;
        MaximumImagePixelCount = maximumImagePixelCount;
        MaximumLoadTime = maximumLoadTime ?? TimeSpan.FromSeconds(DefaultSeconds);
        SvgFiles = svgFiles ?? new XmlParserOptions();
        MaximumSvgShapeCount = maximumSvgShapeCount;
        MaximumSvgImageDepth = maximumSvgImageDepth;
        MaximumFilterDepth = maximumFilterDepth;
        MaximumPasteSize = maximumPasteSize;
        MaximumQuoteLevel = maximumQuoteLevel;
        MaximumHistorySize = maximumHistorySize;
        MaximumRuledCellCount = maximumRuledCellCount;
    }

    internal RenderingLimits CreateRenderingLimits()
    {
        return new RenderingLimits(
            Styles,
            StyleSheets,
            SvgFiles,
            MaximumImagePixelCount,
            MaximumSvgShapeCount,
            MaximumSvgImageDepth,
            MaximumFilterDepth,
            MaximumRuledCellCount,
            MaximumFontSize,
            MaximumFontVariantCount,
            MaximumColumnCount,
            MaximumPlaneCount,
            MaximumLayoutPassCount,
            MaximumPositionCount,
            MaximumCachedTextLength);
    }
}
