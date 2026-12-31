using System;
using HyperText.Css;
using HyperText.Dom;
using HyperText.Editing.Commands;
using HyperText.Editing.History;
using HyperText.Editing.Spelling;
using HyperText.Painting;
using HyperText.Parsing;
using HyperText.Style;

namespace HyperText.Controls.Html;

/// <summary>
/// The limits of a control, which also has some for the editor and for form fields. The largest
/// depth of the tree in <see cref="RenderingLimits.Parser" /> also applies to the editor: a command
/// that would put a list, a quote or a table into a deeper place cannot run.
/// </summary>
public sealed class HtmlLimits : RenderingLimits
{
    private const int DefaultMaximumPasteSize = 20_000_000;

    /// <summary>The limits with their default values.</summary>
    public static new HtmlLimits Default { get; } = new();

    /// <summary>
    /// How many bytes of HTML the editor inserts from the clipboard. The default is 20 million. Of
    /// larger content, the editor only inserts the plain text. When copying, the files of pictures
    /// are left out if the HTML would be larger with them.
    /// </summary>
    public int MaximumPasteSize { get; }

    /// <summary>
    /// How many quotes can be inside of each other when the editor turns a document into plain
    /// text. The default is 50. Further signs for quotes remain a part of the text.
    /// </summary>
    public int MaximumQuoteLevel { get; }

    /// <summary>
    /// How many bytes the editor uses for the changes that the user can undo. The default is 50
    /// million, which is an estimate and does not include pictures. Beyond it, the user cannot undo
    /// the oldest changes anymore. The last change always stays.
    /// </summary>
    public long MaximumHistorySize { get; }

    /// <summary>
    /// How many groups and sets can be inside of each other in the <c>pattern</c> attribute of a
    /// form field. The default is 100. A pattern beyond that allows every value. Much larger values
    /// can need more stack than a thread has.
    /// </summary>
    public int MaximumPatternDepth { get; }

    /// <summary>
    /// How long the comparison of a value with a <c>pattern</c> attribute can last. The default is
    /// one second. A short pattern is enough to keep the comparison busy for years. A pattern that
    /// needs longer allows every value.
    /// </summary>
    public TimeSpan MaximumPatternTime { get; }

    /// <summary>
    /// How many different words stay in memory together with the result of their check for
    /// mistakes. The default is 100,000. A smaller number needs less memory for documents with very
    /// many different words, and a larger one less time.
    /// </summary>
    public int MaximumCachedWordCount { get; }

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
    /// <param name="maximumPasteSize">
    /// How many bytes of HTML the editor inserts from the clipboard.
    /// </param>
    /// <param name="maximumQuoteLevel">
    /// How many quotes can be inside of each other in a plain text.
    /// </param>
    /// <param name="maximumHistorySize">
    /// How many bytes the editor uses for the changes that the user can undo.
    /// </param>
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
    /// <param name="maximumPatternDepth">
    /// How many groups can be inside of each other in the pattern of a form field.
    /// </param>
    /// <param name="maximumPatternTime">
    /// How long the comparison of a value with a pattern can last.
    /// </param>
    /// <param name="maximumCachedTextLength">
    /// How many characters stay in memory together with their glyphs.
    /// </param>
    /// <param name="maximumCachedWordCount">
    /// How many different words stay in memory after the check for mistakes.
    /// </param>
    public HtmlLimits(
        HtmlParserOptions? parser = null,
        CssParserOptions? styleSheets = null,
        StyleOptions? styles = null,
        long maximumImagePixelCount = DefaultMaximumPixelCount,
        TimeSpan? maximumLoadTime = null,
        XmlParserOptions? svgFiles = null,
        int maximumSvgShapeCount = DefaultMaximumShapeCount,
        int maximumSvgImageDepth = DefaultMaximumImageDepth,
        int maximumFilterDepth = DefaultMaximumFilterDepth,
        int maximumPasteSize = DefaultMaximumPasteSize,
        int maximumQuoteLevel = EditOptions.DefaultMaximumQuoteLevel,
        long maximumHistorySize = EditHistory.DefaultMaximumSize,
        long maximumRuledCellCount = DefaultMaximumRuledCellCount,
        int maximumPageCount = DefaultMaximumPageCount,
        long maximumFontSize = DefaultMaximumFontSize,
        int maximumFontVariantCount = DefaultMaximumFontVariantCount,
        int maximumColumnCount = DefaultMaximumColumnCount,
        int maximumPlaneCount = DefaultMaximumPlaneCount,
        int maximumLayoutPassCount = DefaultMaximumLayoutPassCount,
        int maximumPositionCount = DefaultMaximumPositionCount,
        int maximumPatternDepth = DocumentHost.DefaultMaximumPatternDepth,
        TimeSpan? maximumPatternTime = null,
        int maximumCachedTextLength = DefaultMaximumCachedTextLength,
        int maximumCachedWordCount = SpellChecker.DefaultMaximumWordCount)
        : base(
            parser,
            styleSheets,
            styles,
            maximumImagePixelCount,
            maximumLoadTime,
            svgFiles,
            maximumSvgShapeCount,
            maximumSvgImageDepth,
            maximumFilterDepth,
            maximumRuledCellCount,
            maximumPageCount,
            maximumFontSize,
            maximumFontVariantCount,
            maximumColumnCount,
            maximumPlaneCount,
            maximumLayoutPassCount,
            maximumPositionCount,
            maximumCachedTextLength)
    {
        MaximumPasteSize = maximumPasteSize;
        MaximumQuoteLevel = maximumQuoteLevel;
        MaximumHistorySize = maximumHistorySize;
        MaximumPatternDepth = maximumPatternDepth;
        MaximumPatternTime = maximumPatternTime ?? DocumentHost.DefaultMaximumPatternTime;
        MaximumCachedWordCount = maximumCachedWordCount;
    }
}
