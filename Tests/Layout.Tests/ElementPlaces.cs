using System;
using System.Collections.Generic;
using System.Globalization;
using Std.Html.Dom;
using Std.Html.Dom.Elements;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Inline;
using Std.Html.Parsing;
using Std.Html.Style;
using Std.Html.Style.Environment;
using Xunit;

namespace Std.Html.Layout.Tests;

// The places of all elements in the body of a document, in a window of 800 x 600 pixels. The test data contains such texts, with the results
// of "getBoundingClientRect()" in Chrome.
internal sealed class ElementPlaces
{
    private const int WindowWidth = 800;
    private const int WindowHeight = 600;

    private readonly Dictionary<Node, PhysicalRect> _places = [];

    public static string Describe(string html)
    {
        const string StyleSheet = "<style>html { font-size: 20px } * { font-family: Ahem !important }</style>";
        var cancellationToken = TestContext.Current.CancellationToken;
        var document = new HtmlParser(new HtmlParserOptions())
            .ParseDocument("<!DOCTYPE html>" + StyleSheet + html, cancellationToken)
            .Document;
        using var styles = new StyleEngine(document, new StyleEnvironment(new MediaEnvironment()));
        styles.Update(cancellationToken);
        var tree = new LayoutTree(styles, new AhemFontProvider(), new ImageProvider(), cancellationToken);
        var places = new ElementPlaces();
        places.AddBox(tree.Layout(new PhysicalSize(LayoutUnit.FromPixels(WindowWidth), LayoutUnit.FromPixels(WindowHeight)), cancellationToken), default);
        var descriptions = new List<string> { places.Describe(document.Body!) };
        foreach (var node in document.Body!.Descendants)
        {
            // The test data does not contain line breaks.
            if (node is Element element and not HtmlElement { Tag: HtmlTag.Br })
            {
                descriptions.Add(places.Describe(element));
            }
        }

        return string.Join("; ", descriptions);
    }

    // Lines are only interesting because of the boxes in them.
    private void AddBox(BoxFragment box, PhysicalOffset offset)
    {
        if (box.Node is { Source: { } source, PseudoElement: null })
        {
            _places.TryAdd(source, new PhysicalRect(offset, box.Size));
        }

        foreach (var child in box.Children)
        {
            AddBox(child.Fragment, offset + child.Offset);
        }

        foreach (var item in box.Lines)
        {
            if (item is { Kind: LineItemKind.Box, Box: { } inner })
            {
                AddBox(inner, offset + item.Rect.Offset);
            }
        }
    }

    private string Describe(Element element)
    {
        var name = element.Name.LocalName;
        if (!_places.TryGetValue(element, out var place))
        {
            return name;
        }

        var left = Round(place.Offset.Left);
        var top = Round(place.Offset.Top);
        var width = Round(place.Size.Width);
        var height = Round(place.Size.Height);
        return string.Create(CultureInfo.InvariantCulture, $"{name} [{left:0.##} {top:0.##} {width:0.##} {height:0.##}]");
    }

    // JavaScript rounds up in the middle, also for negative numbers.
    private static double Round(LayoutUnit value)
    {
        const int Precision = 100;
        const double Half = 0.5;
        return Math.Floor((value.ToDouble() * Precision) + Half) / Precision;
    }
}
