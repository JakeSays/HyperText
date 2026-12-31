using System.Collections.Generic;
using HyperText.Controls.Html;
using HyperText.Css;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Svg;
using HyperText.Layout.Geometry;
using HyperText.Layout.Links;
using HyperText.Layout.ScrollMarks;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Selectors;

namespace HyperText.Controls.Viewer;

// Goes through the visible links and similar elements of a page in the order of the Tab key.
internal sealed class FocusNavigator
{
    private readonly StyleEngine _styles;
    private readonly ElementPlaces _places;
    private readonly ScrollMarkStore _marks;
    private readonly FocusStops _rules;

    public FocusNavigator(StyleEngine styles, ElementPlaces places, ScrollMarkStore marks, FocusStops rules)
    {
        _styles = styles;
        _places = places;
        _marks = marks;
        _rules = rules;
    }

    // The next element or scroll control, or the previous one. The search starts at the current
    // one, or else at a position in the document, for example where the user clicked. If both are
    // null, the result is the first or the last one. After the end of the message, it is null.
    public StyleTarget? FindNext(StyleTarget? current, DomPosition? start, bool isForward)
    {
        var stops = new FocusOrder(_places, _marks, _rules).FindStops(_styles.Document);
        var step = isForward
            ? 1
            : -1;
        for (var i = FindFirstIndex(stops, current, start, isForward); i >= 0 && i < stops.Count; i += step)
        {
            if (FindPlace(stops[i].Target) is not null)
            {
                return stops[i].Target;
            }
        }

        return null;
    }

    // The place on the page, or null if the user cannot go there. For a link in an image, this is
    // the whole image.
    public PhysicalRect? FindPlace(StyleTarget stop)
    {
        if (stop.PseudoElement is not null)
        {
            return (_styles.FindPartState(stop) & PartState.Disabled) == 0 && _marks.FindNode(stop) is { } node
                ? _places.FindPart(node)
                : null;
        }

        if (_styles.GetStyle(stop.Element).Style is { Text.Visibility: not CssValueKeyword.Visible } or { IsInert: true })
        {
            return null;
        }

        var element = stop.Element switch
        {
            AreaElement area => FindImage(area),
            SvgElement shape => FindImage(shape),
            var other => other,
        };
        return element is null
            ? null
            : _places.Find(element);
    }

    private int FindFirstIndex(List<FocusStop> stops, StyleTarget? current, DomPosition? start, bool isForward)
    {
        if (current is { } target && FindIndex(stops, target) is var index and >= 0)
        {
            return isForward
                ? index + 1
                : index - 1;
        }

        if (current is { PseudoElement: null, Element: var lastElement })
        {
            // The user has clicked an element that the key skips, such as a radio button with
            // another one that is on.
            start ??= DomPosition.GetBefore(lastElement);
        }

        if (start is not { } position)
        {
            return isForward
                ? 0
                : stops.Count - 1;
        }

        if (!isForward)
        {
            return stops.FindLastIndex(stop => DomPosition.GetBefore(stop.Place).CompareTo(position) < 0);
        }

        var next = stops.FindIndex(stop => DomPosition.GetBefore(stop.Place).CompareTo(position) >= 0);
        return next < 0
            ? stops.Count
            : next;
    }

    // For a scroll mark that is not the current one of its group, the result is the place of the
    // current one.
    private int FindIndex(List<FocusStop> stops, StyleTarget target)
    {
        var index = stops.FindIndex(stop => stop.Target == target);
        return index < 0 && _marks.FindList(target) is { } list
            ? stops.FindIndex(stop => stop.Group == list)
            : index;
    }

    // The first image that uses the map of a link
    private static ImageElement? FindImage(AreaElement area)
    {
        foreach (var node in area.Document.Descendants)
        {
            if (node is ImageElement image && ImageMaps.FindMap(image)?.Contains(area) is true)
            {
                return image;
            }
        }

        return null;
    }

    private static SvgRootElement? FindImage(SvgElement shape)
    {
        SvgRootElement? image = null;
        for (Node? node = shape; node is not null; node = node.Parent)
        {
            // An image can be inside of another one, and only the outer one is a box on the page.
            image = node as SvgRootElement ?? image;
        }

        return image;
    }
}
