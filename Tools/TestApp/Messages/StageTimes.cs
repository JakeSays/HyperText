using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Threading;
using Std.Html.Dom;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Geometry;
using Std.Html.Painting.Fonts;
using Std.Html.Painting.Layers;
using Std.Html.Painting.Pages;
using Std.Html.Painting.Svg;
using Std.Html.Parsing;
using Std.Html.Style.Environment;

namespace Std.Html.TestApp.Messages;

// Measures the stages between a message and its picture. The times do not include pictures, web fonts and linked style sheets.
internal sealed class StageTimes
{
    private readonly string _markup;
    private readonly int _width;
    private readonly int _height;
    private readonly SkiaFontProvider _fonts = new();
    private readonly List<string> _stages = [];
    private readonly Dictionary<string, double> _firstTimes = [];
    private readonly Dictionary<string, double> _fastestTimes = [];
    private long _start;

    public StageTimes(string markup, int width, int height)
    {
        _markup = markup;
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
        var document = new HtmlParser(new HtmlParserOptions()).ParseDocument(_markup, cancellationToken).Document;
        End("parse");
        var environment = new StyleEnvironment(new MediaEnvironment(_width, _height), fonts: PageRenderer.CreateMeasurer());
        using var renderer = new PageRenderer(document, environment);
        renderer.Images.IsBlocking = true;
        renderer.Styles.Update(cancellationToken);
        End("styles");
        var tree = new LayoutTree(renderer.Styles, _fonts, renderer.Images, cancellationToken);
        End("boxes");
        var root = tree.Layout(new PhysicalSize(LayoutUnit.FromPixels(_width), LayoutUnit.FromPixels(_height)), cancellationToken);
        End("layout");
        var shapes = SvgScene.Create(tree, root, _fonts, RenderingLimits.Default);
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
