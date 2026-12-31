// Copyright 2013 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Linq;
using HyperText.Css.Values;
using HyperText.Dom;

namespace HyperText.Style.Animations.Timelines;

// The triggers that animations of the page refer to. An element defines them with
// "timeline-trigger-name".
internal sealed class TriggerStore
{
    private readonly Dictionary<(StyleTarget Owner, string Name), TimelineTrigger> _triggers = [];

    // The elements with triggers for the current state of the styles, or null if they have to be
    // collected again. The last one in the document counts, except for elements around the
    // animation.
    private Dictionary<string, List<StyleTarget>>? _owners;
    private TimelineReader? _reader;

    // Updates all triggers after a layout.
    public void Update(TimelineReader reader)
    {
        _reader = reader;
        _owners = null;
        foreach (var ((owner, name), trigger) in _triggers.ToArray())
        {
            if (!Update(owner, name, trigger))
            {
                _triggers.Remove((owner, name));
            }
        }
    }

    // Finds the trigger with a name for an animated element. The result is null if there is none.
    public TimelineTrigger? Find(StyleTarget target, string name)
    {
        if (FindOwner(target, name) is not { } owner)
        {
            return null;
        }

        if (!_triggers.TryGetValue((owner, name), out var trigger))
        {
            trigger = new TimelineTrigger();
            _triggers.Add((owner, name), trigger);
            Update(owner, name, trigger);
        }

        return trigger;
    }

    private static Element? FindScope(Element element, string name)
    {
        for (Node? node = element; node is not null; node = node.GetComposedParent())
        {
            if (node is Element { RenderingData: ElementStyle style } scope && TimelineFinder.Contains(style.Style.Rare.TriggerScope, name))
            {
                return scope;
            }
        }

        return null;
    }

    private static Dictionary<string, List<StyleTarget>> CollectOwners(Document document)
    {
        var owners = new Dictionary<string, List<StyleTarget>>();
        var elements = new Stack<Element>();
        if (document.DocumentElement is { } root)
        {
            elements.Push(root);
        }

        while (elements.TryPop(out var element))
        {
            if (element.RenderingData is not ElementStyle style)
            {
                continue;
            }

            Add(new StyleTarget(element), style.Style);
            foreach (var part in style.PseudoElements)
            {
                Add(new StyleTarget(element, part.PseudoElement, part.Name, part.Owner), part.Style);
            }

            // The stack reverses the order, so the last child has to be the first one.
            var children = new List<Element>();
            foreach (var child in element.ComposedChildren)
            {
                if (child is Element childElement)
                {
                    children.Add(childElement);
                }
            }

            for (var i = children.Count; i >= 1; i--)
            {
                elements.Push(children[i - 1]);
            }
        }

        return owners;

        void Add(StyleTarget owner, ComputedStyle style)
        {
            if (style.Motion.TimelineTriggerName is not CssListValue names)
            {
                return;
            }

            foreach (var item in names.Values)
            {
                if (item is not CssIdentifierValue { Name: var name })
                {
                    continue;
                }

                if (!owners.TryGetValue(name, out var list))
                {
                    list = [];
                    owners.Add(name, list);
                }

                list.Add(owner);
            }
        }
    }

    // The result is false if the element does not define the trigger anymore.
    private bool Update(StyleTarget owner, string name, TimelineTrigger trigger)
    {
        if (!owner.Element.IsConnected
            || TimelineFinder.FindStyle(owner) is not { } style
            || TimelineFinder.FindLastIndex(style.Motion.TimelineTriggerName, name) is not { } index)
        {
            return false;
        }

        var source = TimelineReference.Create(MotionValues.FindItem(style.Motion.TimelineTriggerSource, index));
        TimelineState? state = source is null
            ? null
            : _reader!.Read(owner, source);
        trigger.Update(style, index, state);
        return true;
    }

    // Both elements have to belong to the same element with "trigger-scope".
    private StyleTarget? FindOwner(StyleTarget target, string name)
    {
        _owners ??= CollectOwners(target.Element.Document);
        if (!_owners.TryGetValue(name, out var owners))
        {
            return null;
        }

        if (target.PseudoElement is not null && owners.Contains(target))
        {
            return target;
        }

        var scope = FindScope(target.Element, name);
        for (Node? node = target.Element; node is not null; node = node.GetComposedParent())
        {
            if (node is Element element && owners.Contains(new StyleTarget(element)) && FindScope(element, name) == scope)
            {
                return new StyleTarget(element);
            }
        }

        for (var i = owners.Count; i >= 1; i--)
        {
            if (FindScope(owners[i - 1].Element, name) == scope)
            {
                return owners[i - 1];
            }
        }

        return null;
    }
}
