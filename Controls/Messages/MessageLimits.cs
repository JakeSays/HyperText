using System;
using Std.Html.Css;
using Std.Html.Editing.Commands;
using Std.Html.Editing.History;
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

    /// <summary>The limits of the HTML parser, such as the number of elements.</summary>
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
        long maximumRuledCellCount = RenderingLimits.DefaultMaximumRuledCellCount)
    {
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
            MaximumRuledCellCount);
    }
}
