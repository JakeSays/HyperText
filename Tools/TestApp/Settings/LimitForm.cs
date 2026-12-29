using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Std.Html.Controls.Messages;
using Std.Html.Css;
using Std.Html.Parsing;
using Std.Html.Style;

namespace Std.Html.TestApp.Settings;

// A field for each limit of the control
internal sealed class LimitForm : Grid
{
    private const double SpaceSize = 8;

    private readonly LimitField _nodeCount;
    private readonly LimitField _openElementCount;
    private readonly LimitField _treeDepth;
    private readonly LimitField _blockDepth;
    private readonly LimitField _mathDepth;
    private readonly LimitField _variableLength;
    private readonly LimitField _visitCount;
    private readonly LimitField _functionCallCount;
    private readonly LimitField _animatedElementCount;
    private readonly LimitField _interpolatedPartCount;
    private readonly LimitField _importDepth;
    private readonly LimitField _cachedStyleCount;
    private readonly LimitField _svgNodeCount;
    private readonly LimitField _svgExpandedLength;
    private readonly LimitField _svgShapeCount;
    private readonly LimitField _svgImageDepth;
    private readonly LimitField _filterDepth;
    private readonly LimitField _imagePixelCount;
    private readonly LimitField _fontSize;
    private readonly LimitField _fontVariantCount;
    private readonly LimitField _columnCount;
    private readonly LimitField _ruledCellCount;
    private readonly LimitField _planeCount;
    private readonly LimitField _layoutPassCount;
    private readonly LimitField _positionCount;
    private readonly LimitField _pageCount;
    private readonly LimitField _pasteSize;
    private readonly LimitField _quoteLevel;
    private readonly LimitField _historySize;
    private readonly LimitField _patternDepth;
    private readonly LimitField _patternTime;
    private readonly LimitField _cachedTextLength;
    private readonly LimitField _cachedWordCount;
    private readonly LimitField _loadTime;

    public LimitForm(MessageLimits limits)
    {
        ColumnDefinitions = new ColumnDefinitions("*,Auto");
        ColumnSpacing = SpaceSize;

        // The scroll bar covers this space.
        Margin = new Thickness(0, 0, 2 * SpaceSize, 0);
        _nodeCount = Add("Nodes of the tree", limits.Parser.MaximumNodeCount);
        _openElementCount = Add("Open elements while parsing", limits.Parser.MaximumOpenElementCount);
        _treeDepth = Add("Depth of the tree", limits.Parser.MaximumTreeDepth);
        _blockDepth = Add("Depth of the blocks in a style sheet", limits.StyleSheets.MaximumBlockDepth);
        _mathDepth = Add("Depth of a calculation in a style sheet", limits.StyleSheets.MaximumMathDepth);
        _variableLength = Add("Characters of a value with variables", limits.Styles.MaximumVariableLength);
        _visitCount = Add("Elements that the selector :has() visits", limits.Styles.MaximumVisitCount);
        _functionCallCount = Add("Calls of @function rules for an element", limits.Styles.MaximumFunctionCallCount);
        _animatedElementCount = Add("Elements with animations", limits.Styles.MaximumAnimatedElementCount);
        _interpolatedPartCount = Add("Parts of a value in an animation", limits.Styles.MaximumInterpolatedPartCount);
        _importDepth = Add("Style sheets that import each other", limits.Styles.MaximumImportDepth);
        _cachedStyleCount = Add("Different styles in memory", limits.Styles.MaximumCachedStyleCount);
        _svgNodeCount = Add("Nodes of an SVG file", limits.SvgFiles.MaximumNodeCount);
        _svgExpandedLength = Add("Characters of the entities in an SVG file", limits.SvgFiles.MaximumExpandedLength);
        _svgShapeCount = Add("Shapes in SVG images", limits.MaximumSvgShapeCount);
        _svgImageDepth = Add("Depth of SVG images and patterns", limits.MaximumSvgImageDepth);
        _filterDepth = Add("Steps of an SVG filter", limits.MaximumFilterDepth);
        _imagePixelCount = Add("Pixels of an image", limits.MaximumImagePixelCount);
        _fontSize = Add("Bytes of a web font", limits.MaximumFontSize);
        _fontVariantCount = Add("Variants of a web font", limits.MaximumFontVariantCount);
        _columnCount = Add("Columns", limits.MaximumColumnCount);
        _ruledCellCount = Add("Cells of a grid with lines", limits.MaximumRuledCellCount);
        _planeCount = Add("Planes of a box in space", limits.MaximumPlaneCount);
        _layoutPassCount = Add("Layouts for a single update", limits.MaximumLayoutPassCount);
        _positionCount = Add("Positions of a box beside another one", limits.MaximumPositionCount);
        _pageCount = Add("Pages for printing", limits.MaximumPageCount);
        _pasteSize = Add("Bytes of pasted HTML", limits.MaximumPasteSize);
        _quoteLevel = Add("Levels of quotes in plain text", limits.MaximumQuoteLevel);
        _historySize = Add("Bytes for undo", limits.MaximumHistorySize);
        _patternDepth = Add("Depth of the pattern of a field", limits.MaximumPatternDepth);
        _patternTime = Add("Milliseconds for the pattern of a field", (long)limits.MaximumPatternTime.TotalMilliseconds);
        _cachedTextLength = Add("Characters in memory with their glyphs", limits.MaximumCachedTextLength);
        _cachedWordCount = Add("Checked words in memory", limits.MaximumCachedWordCount);
        _loadTime = Add("Milliseconds for loading", (long)limits.MaximumLoadTime.TotalMilliseconds);
    }

    public MessageLimits CreateLimits()
    {
        var styles = new StyleOptions(
            _variableLength.Count,
            _visitCount.Count,
            _functionCallCount.Count,
            _animatedElementCount.Count,
            _interpolatedPartCount.Count,
            _importDepth.Count,
            _cachedStyleCount.Count);
        return new MessageLimits(
            new HtmlParserOptions(_nodeCount.Count, _openElementCount.Count, _treeDepth.Count),
            new CssParserOptions(_blockDepth.Count, _mathDepth.Count),
            styles,
            svgFiles: new XmlParserOptions(_svgNodeCount.Count, _svgExpandedLength.Count, false),
            maximumSvgShapeCount: _svgShapeCount.Count,
            maximumSvgImageDepth: _svgImageDepth.Count,
            maximumFilterDepth: _filterDepth.Count,
            maximumImagePixelCount: _imagePixelCount.Size,
            maximumFontSize: _fontSize.Size,
            maximumFontVariantCount: _fontVariantCount.Count,
            maximumColumnCount: _columnCount.Count,
            maximumRuledCellCount: _ruledCellCount.Size,
            maximumPlaneCount: _planeCount.Count,
            maximumLayoutPassCount: _layoutPassCount.Count,
            maximumPositionCount: _positionCount.Count,
            maximumPageCount: _pageCount.Count,
            maximumPasteSize: _pasteSize.Count,
            maximumQuoteLevel: _quoteLevel.Count,
            maximumHistorySize: _historySize.Size,
            maximumPatternDepth: _patternDepth.Count,
            maximumPatternTime: _patternTime.Time,
            maximumCachedTextLength: _cachedTextLength.Count,
            maximumCachedWordCount: _cachedWordCount.Count,
            maximumLoadTime: _loadTime.Time);
    }

    private LimitField Add(string label, long value)
    {
        var field = new LimitField(value);
        var row = RowDefinitions.Count;
        RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        var text = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center };
        SetRow(text, row);
        SetRow(field.Control, row);
        SetColumn(field.Control, 1);
        field.Control.Margin = new Thickness(0, 0, 0, SpaceSize / 2);
        Children.AddRange([text, field.Control]);
        return field;
    }
}
