// Copyright 2012 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Style.Values;

namespace HyperText.Style.Animations.Timelines;

// Finds the scroll container or the element for the name of a timeline. The object is only valid
// until the next change of a style.
internal sealed class TimelineFinder
{
    // The results for the names of "timeline-scope", which need a search through all descendants
    private readonly Dictionary<(Element Scope, string Name), ScrollTimeline> _scopedTimelines = [];

    // The result is a missing timeline if the reference consists of a name that is not known.
    public ScrollTimeline Find(StyleTarget target, TimelineReference reference)
    {
        if (reference.Name is not { } name)
        {
            return reference.CreateTimeline(target);
        }

        if (target.PseudoElement is not null && FindOwn(target, name, out _) is { } partTimeline)
        {
            return partTimeline;
        }

        for (Node? node = target.Element; node is not null; node = node.GetComposedParent())
        {
            if (node is not Element element || FindStyle(new StyleTarget(element)) is not { } style)
            {
                continue;
            }

            if (FindOwn(new StyleTarget(element), name, out _) is { } timeline)
            {
                return timeline;
            }

            if (Contains(style.Motion.TimelineScope, name))
            {
                return FindInScope(element, name);
            }
        }

        return ScrollTimeline.Missing;
    }

    // The style of an element or of a part of it. The result is null if it is not displayed.
    public static ComputedStyle? FindStyle(StyleTarget target)
    {
        if (target.Element.RenderingData is not ElementStyle style)
        {
            return null;
        }

        return target.PseudoElement is { } part
            ? style.FindPart(target.Owner, part, target.Name)?.Style
            : style.Style;
    }

    // Whether a list contains a name. The word "all" stands for every name.
    public static bool Contains(CssValue value, string name)
    {
        switch (value)
        {
            case CssKeywordValue { Keyword: CssValueKeyword.All }:
                return true;
            case CssIdentifierValue identifier:
                return identifier.Name == name;
            case CssListValue list:
                foreach (var item in list.Values)
                {
                    if (item is CssIdentifierValue listed && listed.Name == name)
                    {
                        return true;
                    }
                }

                return false;
            default:
                return false;
        }
    }

    // The place of the last equal name in a list, or null
    public static int? FindLastIndex(CssValue value, string name)
    {
        if (value is not CssListValue list)
        {
            return null;
        }

        for (var i = list.Values.Length; i >= 1; i--)
        {
            if (list.Values[i - 1] is CssIdentifierValue identifier && identifier.Name == name)
            {
                return i - 1;
            }
        }

        return null;
    }

    // Finds the timeline that an element defines itself. The count is the number of all those with
    // the name, because an element can be both a scroll container and on its way through another
    // one.
    private static ScrollTimeline? FindOwn(StyleTarget target, string name, out int count)
    {
        count = 0;
        if (FindStyle(target) is not { } style)
        {
            return null;
        }

        ScrollTimeline? timeline = null;
        if (FindLastIndex(style.Motion.ViewTimelineName, name) is { } viewIndex)
        {
            count++;
            var startInset = StyleLength.Auto;
            var endInset = StyleLength.Auto;
            if (FindLimitedItem(style.Motion.ViewTimelineInset, viewIndex) is CssPairValue insets)
            {
                startInset = StyleLength.Create(insets.First);
                endInset = StyleLength.Create(insets.Second);
            }

            timeline = new ScrollTimeline(TimelineKind.View, target, FindAxis(style.Motion.ViewTimelineAxis, viewIndex), startInset, endInset);
        }

        if (FindLastIndex(style.Scroll.ScrollTimelineName, name) is { } scrollIndex)
        {
            count++;
            timeline = new ScrollTimeline(TimelineKind.Self, target, FindAxis(style.Scroll.ScrollTimelineAxis, scrollIndex));
        }

        return timeline;
    }

    private static CssValueKeyword FindAxis(CssValue value, int index)
    {
        return (FindLimitedItem(value, index) as CssKeywordValue)?.Keyword ?? CssValueKeyword.Block;
    }

    // The last item also counts for all names after it.
    private static CssValue? FindLimitedItem(CssValue value, int index)
    {
        return value is CssListValue list
            ? list.Values[int.Min(index, list.Values.Length - 1)]
            : null;
    }

    // Exactly one descendant has to define the name.
    private ScrollTimeline FindInScope(Element scope, string name)
    {
        if (_scopedTimelines.TryGetValue((scope, name), out var result))
        {
            return result;
        }

        ScrollTimeline? timeline = null;
        var count = 0;
        var nodes = new Stack<Element>();
        nodes.Push(scope);
        while (nodes.TryPop(out var element))
        {
            if (element.RenderingData is not ElementStyle style || (element != scope && Contains(style.Style.Motion.TimelineScope, name)))
            {
                continue;
            }

            Add(new StyleTarget(element));
            foreach (var part in style.PseudoElements)
            {
                Add(new StyleTarget(element, part.PseudoElement, part.Name, part.Owner));
            }

            foreach (var child in element.ComposedChildren)
            {
                if (child is Element childElement)
                {
                    nodes.Push(childElement);
                }
            }
        }

        result = count == 1
            ? timeline.GetValueOrDefault()
            : ScrollTimeline.Unresolved;
        _scopedTimelines.Add((scope, name), result);
        return result;

        void Add(StyleTarget target)
        {
            if (FindOwn(target, name, out var ownCount) is { } own)
            {
                timeline = own;
                count += ownCount;
            }
        }
    }
}
