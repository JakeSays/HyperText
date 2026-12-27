using System.Collections.Generic;
using System.Linq;
using Std.Html.Controls.Messages;
using Std.Html.Css;
using Std.Html.Dom;
using Std.Html.Dom.Elements;
using Std.Html.Dom.Focus;
using Std.Html.Dom.Svg;
using Std.Html.Layout.Geometry;
using Std.Html.Painting.Pages;
using Std.Html.Style;

namespace Std.Html.Controls.Viewer;

// Goes through the visible links of a page in the order of the Tab key.
internal sealed class LinkNavigator
{
    private readonly StyleEngine _styles;
    private readonly ElementPlaces _places;

    public LinkNavigator(StyleEngine styles, ElementPlaces places)
    {
        _styles = styles;
        _places = places;
    }

    // The next link, or the previous one. The search starts at the current link, or else at a position in the document, for example where
    // the user clicked. If both are null, the result is the first or the last link. After the end of the message, it is null.
    public Element? FindNext(Element? current, DomPosition? start, bool isForward)
    {
        var links = FindLinks();
        var step = isForward
            ? 1
            : -1;
        for (var i = FindFirstIndex(links, current, start, isForward); i >= 0 && i < links.Count; i += step)
        {
            if (FindPlace(links[i]) is not null)
            {
                return links[i];
            }
        }

        return null;
    }

    // The place on the page, or null if the user cannot see the link. For a link in an image, this is the whole image.
    public PhysicalRect? FindPlace(Element link)
    {
        if (_styles.GetStyle(link).Style.Text.Visibility is not CssValueKeyword.Visible)
        {
            return null;
        }

        var element = link switch
        {
            AreaElement area => FindImage(area),
            SvgElement shape => FindImage(shape),
            _ => link,
        };
        return element is null
            ? null
            : _places.Find(element);
    }

    // Links with a number come first, and all others follow in the order of the document.
    private List<Element> FindLinks()
    {
        var links = new List<Element>();
        foreach (var node in _styles.Document.Descendants)
        {
            if (node is HyperlinkElement or SvgAnchorElement && node is Element { TabIndex: >= 0 } link && FocusRules.IsFocusable(link))
            {
                links.Add(link);
            }
        }

        return [.. links.OrderBy(static link => link.TabIndex == 0 ? int.MaxValue : link.TabIndex)];
    }

    private static int FindFirstIndex(List<Element> links, Element? current, DomPosition? start, bool isForward)
    {
        if (current is not null && links.IndexOf(current) is var index and >= 0)
        {
            return isForward
                ? index + 1
                : index - 1;
        }

        if (start is not { } position)
        {
            return isForward
                ? 0
                : links.Count - 1;
        }

        if (!isForward)
        {
            return links.FindLastIndex(link => DomPosition.GetBefore(link).CompareTo(position) < 0);
        }

        var next = links.FindIndex(link => DomPosition.GetBefore(link).CompareTo(position) >= 0);
        return next < 0
            ? links.Count
            : next;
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
