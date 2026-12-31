using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using HyperText.Dom;
using HyperText.Layout.Anchors;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Sizing;
using HyperText.Layout.Snapping;
using HyperText.Parsing;
using HyperText.Style;
using HyperText.Style.Environment;
using Xunit;

namespace HyperText.Layout.Tests;

// The places of all elements in the body of a document, in a window of 800 x 600 pixels. The test
// data contains such texts, with the results of "getBoundingClientRect()" in Chrome.
internal sealed class ElementPlaces
{
    private const int WindowWidth = 800;
    private const int WindowHeight = 600;
    private const int MaximumLayoutCount = 10;
    private const string ScrollProperty = "--scroll:";

    private readonly Dictionary<Node, PhysicalRect> _places = [];
    private readonly Dictionary<Node, List<PhysicalRect>> _textPlaces = [];
    private readonly bool _includesTexts;

    private ElementPlaces(bool includesTexts)
    {
        _includesTexts = includesTexts;
    }

    // Compares the places in all documents of a file with those in Chrome 159. Each line contains a
    // document and its places, and possibly also those of all parts of its texts. The action
    // prepares each tree for its layout.
    public static void CheckFile(string name, bool includesTexts = false, Action<LayoutTree>? configure = null)
    {
        const int DisplayedCount = 5;
        var differences = new List<string>();
        foreach (var line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "TestData", name)))
        {
            var fields = line.Split('\t');
            var actual = Describe(fields[0], includesTexts: includesTexts, configure: configure);
            if (actual != fields[1])
            {
                differences.Add($"{fields[0]}\n    Chrome {fields[1]}\n    actual {actual}");
            }
        }

        Assert.True(differences.Count == 0, string.Join('\n', differences.Take(DisplayedCount)));
    }

    // The number of columns has a limit unless it is null. With "--scroll: 10,20" in its attribute
    // "style", an element has another scroll position, and the body stands for the window.
    public static string Describe(string html, int? maximumColumnCount = null, bool includesTexts = false, Action<LayoutTree>? configure = null)
    {
        const string StyleSheet = "<style>html { font-size: 20px } * { font-family: Ahem !important }</style>";
        var cancellationToken = TestContext.Current.CancellationToken;
        var document = new HtmlParser(new HtmlParserOptions())
            .ParseDocument("<!DOCTYPE html>" + StyleSheet + html, cancellationToken)
            .Document;
        using var styles = new StyleEngine(document, new StyleEnvironment(new MediaEnvironment()));
        styles.Update(cancellationToken);
        var tree = new LayoutTree(styles, new AhemFontProvider(), new ImageProvider(), cancellationToken)
        {
            MaximumColumnCount = maximumColumnCount ?? LayoutTree.DefaultMaximumColumnCount,
        };
        configure?.Invoke(tree);
        var windowSize = new PhysicalSize(LayoutUnit.FromPixels(WindowWidth), LayoutUnit.FromPixels(WindowHeight));
        var root = tree.Layout(windowSize, cancellationToken);
        for (var i = 1; i < MaximumLayoutCount && (AnchoredStyles.Update(tree) | ContainerMeasurer.Update(tree)); i++)
        {
            // Some styles depend on the result of the layout.
            styles.Update(cancellationToken);
            tree.Update(cancellationToken);
            root = tree.Layout(windowSize, cancellationToken);
        }

        if (html.Contains(ScrollProperty, StringComparison.Ordinal))
        {
            var states = new Dictionary<LayoutNode, ScrollState>();
            FindStates(root, states);
            tree.ScrollPositions.FinishFrame();
            Scroll(tree, tree.Root, states);

            // The layout itself only limits the position if something on the page depends on it.
            var size = tree.MeasureOverflow(root);
            var limit = new PhysicalOffset(
                LayoutUnit.FromPixels((size.Width - windowSize.Width).ToNearestInteger()).ClampNegativeToZero(),
                LayoutUnit.FromPixels((size.Height - windowSize.Height).ToNearestInteger()).ClampNegativeToZero());
            tree.WindowPosition = new PhysicalOffset(
                LayoutUnit.Min(tree.WindowPosition.Left, limit.Left),
                LayoutUnit.Min(tree.WindowPosition.Top, limit.Top));
            root = tree.Layout(windowSize, cancellationToken);
        }

        var places = new ElementPlaces(includesTexts);
        places.AddBox(root, default(PhysicalOffset) - tree.WindowPosition);
        var descriptions = new List<string> { places.Describe(document.Body!) };
        foreach (var node in document.Body!.Descendants)
        {
            // The test data does not contain elements that only influence others.
            if (node is Element { Tag: HtmlTag.Br or HtmlTag.Col or HtmlTag.Colgroup or HtmlTag.Wbr })
            {
                continue;
            }

            if (node is Element element)
            {
                descriptions.Add(places.Describe(element));
            }
            else if (includesTexts && places._textPlaces.TryGetValue(node, out var parts))
            {
                var sortedParts = parts.OrderBy(static part => part.Offset.Top).ThenBy(static part => part.Offset.Left);
                descriptions.Add("text " + string.Join(' ', sortedParts.Select(Describe)));
            }
        }

        return string.Join("; ", descriptions);
    }

    private static void FindStates(BoxFragment box, Dictionary<LayoutNode, ScrollState> states)
    {
        if (box.Scroll is { } state)
        {
            states[box.Node] = state;
        }

        foreach (var child in box.Children)
        {
            FindStates(child.Fragment, states);
        }

        foreach (var item in box.Lines)
        {
            if (item.Box is { IsInlineBox: false } inner)
            {
                FindStates(inner, states);
            }
        }
    }

    // Moves the boxes in a container and the window to the positions in the markup.
    private static void Scroll(LayoutTree tree, LayoutContainer container, Dictionary<LayoutNode, ScrollState> states)
    {
        foreach (var child in container.Children)
        {
            if (child is LayoutBox { PseudoElement: null, Source: Element element } box && FindPosition(element) is { } position)
            {
                if (element == element.Document.Body)
                {
                    tree.WindowPosition = position;
                }
                else if (box.IsScrollContainer)
                {
                    tree.ScrollPositions.Change(box, FindEnd(tree, box, position, states));
                }
            }

            if (child is LayoutContainer inner)
            {
                Scroll(tree, inner, states);
            }
        }
    }

    // Where the content of a box stops if a script changes one direction of its scroll position
    // after the other
    private static PhysicalOffset FindEnd(LayoutTree tree, LayoutBox box, PhysicalOffset position, Dictionary<LayoutNode, ScrollState> states)
    {
        if (!states.TryGetValue(box, out var state) || state.Snaps is not { } snaps)
        {
            return position;
        }

        var horizontalEnd = new PhysicalOffset(position.Left, state.Position.Top);
        var result = snaps.Find(new EndSnapStrategy(horizontalEnd, true, false));
        state = new ScrollState(state, result.Position ?? horizontalEnd, new SnapContainer(snaps, result.Targets));
        var verticalEnd = new PhysicalOffset(state.Position.Left, position.Top);
        result = state.Snaps!.Find(new EndSnapStrategy(verticalEnd, false, true));
        tree.ScrollPositions.ChangeSnapTargets(box, result.Targets);
        return result.Position ?? verticalEnd;
    }

    private static PhysicalOffset? FindPosition(Element element)
    {
        // The last one counts, as in Chrome.
        var style = element.GetAttribute("style") ?? "";
        var start = style.LastIndexOf(ScrollProperty, StringComparison.Ordinal);
        if (start < 0)
        {
            return null;
        }

        var numbers = style[(start + ScrollProperty.Length)..].Split(';')[0].Split(',');
        return new PhysicalOffset(
            LayoutUnit.FromPixels(int.Parse(numbers[0], CultureInfo.InvariantCulture)),
            LayoutUnit.FromPixels(int.Parse(numbers[1], CultureInfo.InvariantCulture)));
    }

    // Lines are only interesting because of the boxes in them.
    private void AddBox(BoxFragment box, PhysicalOffset offset)
    {
        if (box.Node is { Source: { } source, PseudoElement: null })
        {
            // A box can have parts in several columns. If all of them are empty, the last one
            // counts.
            var place = new PhysicalRect(offset, box.Size);
            _places[source] = _places.TryGetValue(source, out var earlierPlace) && !earlierPlace.IsEmpty
                ? earlierPlace.Unite(place)
                : place;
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
            else if (_includesTexts && item.Kind is LineItemKind.Text or LineItemKind.GeneratedText && item.Node is LayoutText { Source: Dom.Text text, PseudoElement: null })
            {
                if (!_textPlaces.TryGetValue(text, out var parts))
                {
                    parts = [];
                    _textPlaces.Add(text, parts);
                }

                parts.Add(item.Rect.Move(offset));
            }
        }
    }

    private string Describe(Element element)
    {
        var name = element.Name.LocalName;
        return _places.TryGetValue(element, out var place)
            ? $"{name} {Describe(place)}"
            : name;
    }

    private static string Describe(PhysicalRect place)
    {
        var left = Round(place.Offset.Left);
        var top = Round(place.Offset.Top);
        var width = Round(place.Size.Width);
        var height = Round(place.Size.Height);
        return string.Create(CultureInfo.InvariantCulture, $"[{left:0.##} {top:0.##} {width:0.##} {height:0.##}]");
    }

    // JavaScript rounds up in the middle, also for negative numbers.
    private static double Round(LayoutUnit value)
    {
        const int Precision = 100;
        const double Half = 0.5;
        return Math.Floor((value.ToDouble() * Precision) + Half) / Precision;
    }
}
