using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Threading;
using HyperText.Dom;
using HyperText.Fonts;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Pages;
using HyperText.Painting;
using HyperText.Painting.Layers;
using HyperText.Painting.Pages;
using HyperText.Painting.Svg;
using HyperText.Parsing;
using HyperText.Style.Environment;

namespace HyperText.TestApp.Messages;

// Measures the stages between a message and its picture. The times do not include pictures, web
// fonts and linked style sheets.
internal sealed class StageTimes
{
    private readonly OpenedMessage _message;
    private readonly int _width;
    private readonly int _height;
    private readonly SkiaFontProvider _fonts = new();
    private readonly List<string> _stages = [];
    private readonly Dictionary<string, double> _firstTimes = [];
    private readonly Dictionary<string, double> _fastestTimes = [];
    private long _start;

    public StageTimes(OpenedMessage message, int width, int height)
    {
        _message = message;
        _width = width;
        _height = height;
    }

    // The first round includes the time for loading fonts and for the compiler of the runtime.
    public string Measure(CancellationToken cancellationToken)
    {
        const int MinimumRoundCount = 5;
        const int Seconds = 1;
        var counts = "";
        var start = Stopwatch.GetTimestamp();
        for (var round = 0; round < MinimumRoundCount || Stopwatch.GetElapsedTime(start).TotalSeconds < Seconds; round++)
        {
            counts = MeasureRound(cancellationToken);
        }

        var text = new StringBuilder();
        AppendLine(text, $"{"",-20}{"first ms",12}{"fastest ms",12}");
        foreach (var stage in _stages)
        {
            AppendLine(text, $"{stage,-20}{_firstTimes[stage],12:F2}{_fastestTimes[stage],12:F2}");
        }

        return text.AppendLine().Append(counts).ToString();
    }

    private static void AppendLine(StringBuilder text, FormattableString line)
    {
        text.AppendLine(line.ToString(CultureInfo.InvariantCulture));
    }

    private string MeasureRound(CancellationToken cancellationToken)
    {
        _start = Stopwatch.GetTimestamp();
        var document = _message.Picture is null
            ? new HtmlParser(new HtmlParserOptions()).ParseDocument(_message.Source, cancellationToken).Document
            : SvgPicture.Parse(_message.Source, new XmlParserOptions(), cancellationToken).Document;
        End("parse");
        var environment = new StyleEnvironment(new MediaEnvironment(_width, _height), fonts: PageRenderer.CreateMeasurer());
        using var renderer = new PageRenderer(document, environment);
        renderer.Images.IsBlocking = true;
        renderer.Styles.Update(cancellationToken);
        End("styles");
        var window = new PhysicalSize(LayoutUnit.FromPixels(_width), LayoutUnit.FromPixels(_height));

        // An SVG file fills the window here, while it has its own size in the viewer.
        PhysicalSize? imageSize = _message.Picture is null
            ? null
            : window;
        var tree = new LayoutTree(renderer.Styles, _fonts, renderer.Images, cancellationToken, imageSize) { IsImage = imageSize is not null };
        End("boxes");
        var root = tree.Layout(window, cancellationToken);
        End("layout");
        var shapes = SvgPaintScene.Create(tree, root, RenderingLimits.Default);
        var list = DocumentPainter.Paint(tree, root, shapes, PageMeasurer.Measure(root));
        End("display list");
        return DescribeCounts(document, list.Steps.Length);
    }

    private static string DescribeCounts(Document document, int stepCount)
    {
        var nodeCount = 0;
        var elementCount = 0;
        foreach (var node in document.Descendants)
        {
            nodeCount++;
            if (node is Element)
            {
                elementCount++;
            }
        }

        return $"{nodeCount} nodes, {elementCount} elements, {stepCount} steps in the display list";
    }

    private void End(string stage)
    {
        var time = Stopwatch.GetElapsedTime(_start).TotalMilliseconds;
        if (_firstTimes.TryAdd(stage, time))
        {
            _stages.Add(stage);
            _fastestTimes.Add(stage, time);
        }
        else
        {
            _fastestTimes[stage] = double.Min(_fastestTimes[stage], time);
        }

        _start = Stopwatch.GetTimestamp();
    }
}
