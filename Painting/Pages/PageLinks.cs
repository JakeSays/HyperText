using System;
using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Svg;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Painting.Display;
using HyperText.Painting.Geometry;
using HyperText.Painting.Outlines;
using HyperText.Painting.Svg;

namespace HyperText.Painting.Pages;

// Adds the areas of links to a printed page, so that they work in a PDF file.
internal static class PageLinks
{
    private const string ScriptScheme = "javascript:";

    // A link that is a box of its own, or an image with links on it
    public static void AddBox(DisplayListBuilder list, BoxFragment box, PhysicalOffset offset)
    {
        if (box.Node.PseudoElement is not null)
        {
            return;
        }

        if (box.Node.Source is AnchorElement link)
        {
            Add(list, link, OutlineCollector.FindLinkAreas(box, offset));
        }
        else if (box.Node.Source is ImageElement image && ImageMaps.FindMap(image) is { } map)
        {
            AddMap(list, map, new PhysicalRect(offset, box.Size), box.Style.EffectiveZoom);
        }
    }

    // A link in the lines of a block. The index is that of its first part.
    public static void AddInline(DisplayListBuilder list, BoxFragment block, PhysicalOffset offset, int index)
    {
        var node = block.Lines[index].Node;
        if (node is { Source: AnchorElement link, PseudoElement: null })
        {
            Add(list, link, OutlineCollector.FindLinkAreas(block, offset, node));
        }
    }

    public static void AddShape(DisplayListBuilder list, SvgNode node)
    {
        if (node is { Element: SvgAnchorElement link, StrokeBounds: { } bounds })
        {
            Add(list, link, bounds);
        }
    }

    // The areas in a map can have other shapes, but a PDF file only knows rectangles.
    private static void AddMap(DisplayListBuilder list, MapElement map, PhysicalRect box, float zoom)
    {
        foreach (var node in map.Descendants)
        {
            if (node is AreaElement area && ImageMaps.CreatePath(area, box, zoom) is { } path)
            {
                Add(list, area, path.FindBounds().Intersect(PaintRect.FromExactRect(box)));
            }
        }
    }

    private static void Add(DisplayListBuilder list, Element link, List<PhysicalRect> areas)
    {
        var mergedAreas = new List<PhysicalRect>();
        foreach (var area in areas)
        {
            // The box of a line already includes its text, and an image can be higher than this box.
            var index = mergedAreas.FindIndex(other => IsOnePlace(other, area));
            if (index < 0)
            {
                mergedAreas.Add(area);
            }
            else
            {
                mergedAreas[index] = mergedAreas[index].UniteEvenIfEmpty(area);
            }
        }

        foreach (var area in mergedAreas)
        {
            Add(list, link, PaintRect.FromExactRect(area));
        }
    }

    // Whether an area includes the other one, or both have the same sides and touch each other. A common rectangle does not contain anything else
    // then.
    private static bool IsOnePlace(PhysicalRect first, PhysicalRect second)
    {
        var union = first.UniteEvenIfEmpty(second);
        var hasSameSides = first.Left == second.Left && first.Right == second.Right;
        return union == first || union == second || (hasSameSides && first.Top <= second.Bottom && second.Top <= first.Bottom);
    }

    private static void Add(DisplayListBuilder list, Element link, PaintRect area)
    {
        if (InnerLinks.FindAddressText(link) is not { } text)
        {
            return;
        }

        if (InnerLinks.FindFragment(link, text) is { } fragment)
        {
            list.Add(new LinkStep(area, fragment, true));
        }
        else if (link.Document.ResolveAddress(text) is { } address && !address.Href.StartsWith(ScriptScheme, StringComparison.Ordinal))
        {
            list.Add(new LinkStep(area, address.Href, false));
        }
    }
}
