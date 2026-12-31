// Copyright 2009 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HyperText.Controls.Fields;
using HyperText.Controls.Html;
using HyperText.Css;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Layout.Boxes;
using HyperText.Layout.ScrollMarks;
using HyperText.Style;

namespace HyperText.Controls.Viewer;

// Finds all links and similar elements of a document in the order of the Tab key. This is the order
// of the document, except for elements with a number, for the items of boxes with the property
// "reading-flow", and for scroll buttons and marks, which are before the element that scrolls:
// https://drafts.csswg.org/css-overflow-5/#focus-order
internal sealed class FocusOrder
{
    private readonly ElementPlaces _places;
    private readonly ScrollMarkStore _marks;
    private readonly FocusStops _rules;
    private readonly List<FocusStop> _stops = [];

    // The groups of scroll marks, for each element that scrolls
    private readonly Dictionary<Element, ScrollMarkList> _groups = [];

    // The elements that work like the content of a tab. The key only goes to the content of the
    // current one, directly after its mark.
    private readonly HashSet<Element> _tabs = [];
    private readonly InactiveTabs _inactiveTabs;

    public FocusOrder(ElementPlaces places, ScrollMarkStore marks, FocusStops rules)
    {
        _places = places;
        _marks = marks;
        _rules = rules;
        _inactiveTabs = InactiveTabs.Find(marks);
        foreach (var list in marks.Lists)
        {
            if (list.Group is null)
            {
                // These marks are usual links.
                continue;
            }

            _groups.Add(list.Key.Element, list);
            if (list.HasTabs)
            {
                // As in Chrome, the content of a column does not follow its mark.
                _tabs.UnionWith(list.Marks.Where(static mark => mark.ColumnIndex is null).Select(static mark => mark.Target.Element));
            }
        }
    }

    // The result also contains the buttons that do not have an effect at the moment.
    public List<FocusStop> FindStops(Document document)
    {
        var stops = new List<FocusStop>();
        CollectContent(document, stops);
        Add(stops);
        return _stops;
    }

    // Whether the Tab key goes to an element. If a box that can scroll lacks a link, this is the
    // only way to scroll the box with the keyboard.
    private bool IsStop(Element element)
    {
        return (_rules.IsStop(element) || (CanScroll(element) && !HasInnerStop(element)))
            && !FieldUse.IsRepresentedByOther(element)
            && (_places.FindNode(element) is not { } node || !_inactiveTabs.Contains(node));
    }

    private bool CanScroll(Element element)
    {
        return element is HtmlElement and not FormFieldElement
            && !element.HasAttribute(HtmlAttribute.Tabindex)
            && _places.CanScroll(element);
    }

    private bool HasInnerStop(Element element)
    {
        foreach (var node in element.Descendants)
        {
            if (node is Element inner && _rules.IsStop(inner))
            {
                return true;
            }
        }

        return false;
    }

    // Finds the stops that share their numbers with the ones around a container. The numbers in a
    // box with an order of its own do not have an effect outside of it.
    private void CollectContent(ContainerNode container, List<FocusStop> stops)
    {
        var node = container.FirstChild;
        while (node is not null)
        {
            var isSeparate = false;
            if (node is Element element)
            {
                var isTab = _tabs.Contains(element);
                isSeparate = isTab || HasOwnOrder(element);
                if (!isTab)
                {
                    Collect(element, stops);
                }
            }

            node = isSeparate
                ? node.GetNextSkippingChildren(container)
                : node.GetNext(container);
        }
    }

    private void Collect(Element element, List<FocusStop> stops)
    {
        if (_groups.TryGetValue(element, out var group))
        {
            CollectMarks(group, stops);
        }

        foreach (var button in _marks.Buttons)
        {
            if (button.Target.Element == element)
            {
                stops.Add(new FocusStop(button.Target));
            }
        }

        if (HasOwnOrder(element) || IsStop(element))
        {
            stops.Add(new FocusStop(element, _rules.FindNumber(element)));
        }
    }

    // The arrow keys go to the other tabs, so only the current one is a stop.
    private void CollectMarks(ScrollMarkList group, List<FocusStop> stops)
    {
        if (!group.HasTabs)
        {
            stops.AddRange(group.Marks.Select(mark => new FocusStop(mark.Target, group)));
            return;
        }

        var current = _marks.GetSelection(group.Key).Mark is { } target
            ? group.Find(target)
            : null;
        if ((current ?? group.Marks.FirstOrDefault()) is { } tab)
        {
            stops.Add(new FocusStop(tab.Target, group));
        }
    }

    // Elements with a number come first.
    private void Add(List<FocusStop> stops)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        var sortedStops = stops.OrderBy(static stop => stop.Number is > 0 and var number
            ? number
            : int.MaxValue);
        foreach (var stop in sortedStops)
        {
            if (stop.Target.PseudoElement is null)
            {
                AddElement(stop);
                continue;
            }

            _stops.Add(stop);
            if (stop is { Group.HasTabs: true, Target.ColumnIndex: null })
            {
                AddTab(stop.Target.Element);
            }
        }
    }

    private void AddElement(FocusStop stop)
    {
        var element = stop.Target.Element;
        if (IsStop(element))
        {
            _stops.Add(stop);
        }

        if (HasOwnOrder(element))
        {
            AddItems(element, _places.FindBlock(element)?.ReadingItems);
        }
    }

    private void AddTab(Element content)
    {
        var stops = new List<FocusStop>();
        Collect(content, stops);
        if (!HasOwnOrder(content))
        {
            CollectContent(content, stops);
        }

        Add(stops);
    }

    // Adds the content of a box with an order of its own. Boxes that are not items, such as
    // absolute ones, follow at the end.
    private void AddItems(Element container, List<LayoutBox>? items)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        var children = new List<Element>();
        var knownChildren = new HashSet<Element>();
        foreach (var item in items ?? [])
        {
            // An item can be inside of an element that lacks a box.
            var child = item.Source as Element;
            while (child is not null && child.Parent != container)
            {
                child = child.Parent as Element;
            }

            if (child is not null && item.PseudoElement is null && knownChildren.Add(child))
            {
                children.Add(child);
            }
        }

        for (var node = container.FirstChild; node is not null; node = node.NextSibling)
        {
            if (node is Element child && knownChildren.Add(child))
            {
                children.Add(child);
            }
        }

        foreach (var child in children.OrderBy(static child => FindStyle(child)?.Rare.ReadingOrder ?? 0))
        {
            if (_tabs.Contains(child))
            {
                continue;
            }

            var stops = new List<FocusStop>();
            Collect(child, stops);
            Add(stops);
            if (HasOwnOrder(child))
            {
                continue;
            }

            if (FindStyle(child) is { Box.Display.IsContents: true })
            {
                AddItems(child, items);
            }
            else
            {
                stops.Clear();
                CollectContent(child, stops);
                Add(stops);
            }
        }
    }

    private static ComputedStyle? FindStyle(Element element)
    {
        return (element.RenderingData as ElementStyle)?.Style;
    }

    // Whether the property "reading-flow" has an effect. Each of its values only fits to some kinds
    // of boxes.
    private static bool HasOwnOrder(Element element)
    {
        if (FindStyle(element) is not { Rare.ReadingFlow: not CssValueKeyword.Normal and var flow } style)
        {
            return false;
        }

        return style.Box.Display.Inside switch
        {
            CssValueKeyword.Flex => flow is CssValueKeyword.FlexFlow or CssValueKeyword.FlexVisual or CssValueKeyword.SourceOrder,
            CssValueKeyword.Grid => flow is CssValueKeyword.GridRows or CssValueKeyword.GridColumns or CssValueKeyword.GridOrder or CssValueKeyword.SourceOrder,
            CssValueKeyword.Flow or CssValueKeyword.FlowRoot => flow is CssValueKeyword.SourceOrder && !style.Box.Display.IsInline,
            _ => false,
        };
    }
}
