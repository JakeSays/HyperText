// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Linq;
using HyperText.Css.Conditions;
using HyperText.Dom;
using HyperText.Style.Cascade;

namespace HyperText.Style.Containers;

// The elements that conditions of "@container" and units such as "cqw" relate to. Their sizes come
// from the last layout. If one of them has another size after the next layout, the styles that
// depend on it are computed again. The size of a container never depends on its content, so this
// always ends.
internal sealed class ContainerStates
{
    private readonly Dictionary<Element, ContainerState> _states = [];

    // Creates the object that tests the conditions. The one for the current element cannot do this
    // at the same time.
    private Func<StyleCascade>? _createCascade;
    private StyleCascade? _freeCascade;

    // Whether styles have already changed in this frame because of the function "scroll-state()".
    // Such a style can change the state again, for example if a sticky box becomes smaller at the
    // edge. So the next change has to wait for the next frame, as in Chrome.
    private bool _hasChangedScrolling;

    public bool IsEmpty => _states.Count == 0;

    // Whether a condition contains a length that depends on the window.
    public bool DependsOnViewport { get; private set; }

    // Prepares everything for new rules or another window. The sizes stay, because most of them
    // will be the same.
    public void Start(Func<StyleCascade> createCascade)
    {
        _createCascade = createCascade;
        _freeCascade = null;
        DependsOnViewport = false;
    }

    public bool Contains(Element element)
    {
        return _states.ContainsKey(element);
    }

    // The results of the last layout for an element. The styles of its descendants are based on
    // them.
    public ContainerSize FindSize(Element element)
    {
        return _states.TryGetValue(element, out var state)
            ? state.Size
            : default;
    }

    // Removes the results for an element that gets a new style. Its descendants get new ones after
    // it, and test the conditions again.
    public void Forget(Element element)
    {
        if (_states.TryGetValue(element, out var state))
        {
            state.Results.Clear();
            state.IsUsedByUnits = false;
        }
    }

    // Whether the rules of a group apply to an element, or to a part such as "::before".
    public bool Matches(ContainerGroup group, Element element, bool isPart)
    {
        for (var current = group; current is not null; current = current.Outer)
        {
            if (!MatchesAny(current, element, isPart))
            {
                return false;
            }
        }

        return true;
    }

    // The width or the height of the closest container in CSS pixels. The result is null if there
    // is none, and the window has to replace it.
    public float? FindLength(Element element, bool isPart, bool isWidth)
    {
        for (var node = FindStart(element, isPart); node is not null; node = node.GetComposedParent())
        {
            if (node is not Element { RenderingData: ElementStyle { Style: var style } } container || !AllowsTests(container, style, isWidth))
            {
                continue;
            }

            var state = GetState(container);
            state.IsUsedByUnits = true;
            var length = isWidth
                ? state.Size.Width
                : state.Size.Height;
            if (length is not null)
            {
                return length / style.EffectiveZoom;
            }
        }

        return null;
    }

    public void StartFrame()
    {
        _hasChangedScrolling = false;
    }

    // Stores the sizes after a layout. The result contains the elements whose descendants need
    // another style now.
    public List<Element> Update(Dictionary<Element, ContainerSize> sizes)
    {
        foreach (var (element, state) in _states.ToArray())
        {
            var isUsed = state.IsUsedByUnits || state.Results.Count > 0;
            if (!isUsed || !element.IsConnected)
            {
                _states.Remove(element);
            }
        }

        // The user can scroll another distance after each change of the sizes, so these are first.
        var changedElements = Update(sizes, false);
        if (changedElements.Count > 0 || _hasChangedScrolling)
        {
            return changedElements;
        }

        changedElements = Update(sizes, true);
        _hasChangedScrolling = changedElements.Count > 0;
        return changedElements;
    }

    private static bool AllowsTests(Element element, ComputedStyle style, bool isWidth)
    {
        var type = style.Direction.IsHorizontal == isWidth
            ? ContainerTypes.InlineSize
            : ContainerTypes.BlockSize;
        return (ContainerSelector.FindTypes(element, style) & type) != 0;
    }

    // The containers of a part include its own element.
    private static Node? FindStart(Element element, bool isPart)
    {
        return isPart
            ? element
            : element.GetComposedParent();
    }

    private bool MatchesAny(ContainerGroup group, Element element, bool isPart)
    {
        foreach (var selector in group.Selectors)
        {
            if (selector.SelectsAny
                && FindContainer(selector, element, isPart) is { } container
                && (selector.Condition is null || Test(container, selector.Condition, group.Tree)))
            {
                return true;
            }
        }

        return false;
    }

    private static Element? FindContainer(ContainerSelector selector, Element element, bool isPart)
    {
        for (var node = FindStart(element, isPart); node is not null; node = node.GetComposedParent())
        {
            if (node is Element { RenderingData: ElementStyle { Style: var style } } container && selector.Matches(container, style))
            {
                return container;
            }
        }

        return null;
    }

    private List<Element> Update(Dictionary<Element, ContainerSize> sizes, bool includesScrolling)
    {
        // A condition can depend on the size of another container, so all sizes are necessary
        // before the first test.
        var resizedElements = new List<Element>();
        foreach (var (element, state) in _states)
        {
            var size = sizes.GetValueOrDefault(element);
            if (!includesScrolling)
            {
                size = new ContainerSize(size, state.Size.Scrolling);
            }

            if (size != state.Size)
            {
                state.Size = size;
                resizedElements.Add(element);
            }
        }

        return resizedElements.FindAll(element => _states[element].IsUsedByUnits || HasOtherResult(element, _states[element]));
    }

    private bool Test(Element container, CssCondition condition, ContainerNode? tree)
    {
        var state = GetState(container);
        if (!state.Results.TryGetValue((condition, tree), out var result))
        {
            result = Evaluate(container, state, condition, tree);
            state.Results.Add((condition, tree), result);
        }

        return result;
    }

    private bool HasOtherResult(Element container, ContainerState state)
    {
        foreach (var ((condition, tree), result) in state.Results)
        {
            if (Evaluate(container, state, condition, tree) != result)
            {
                return true;
            }
        }

        return false;
    }

    private bool Evaluate(Element container, ContainerState state, CssCondition condition, ContainerNode? tree)
    {
        if (_createCascade is null || container.RenderingData is not ElementStyle { Style: var style })
        {
            return false;
        }

        // A condition can contain a function that tests a container further outside.
        var cascade = _freeCascade ?? _createCascade();
        _freeCascade = null;
        var parent = (container.GetComposedParent()?.RenderingData as ElementStyle)?.Style ?? ComputedStyle.Initial;
        var root = (container.Document.DocumentElement?.RenderingData as ElementStyle)?.Style;
        var result = cascade.EvaluateContainer(condition, tree, container, style, parent, root, state.Size, out var dependsOnViewport);
        _freeCascade = cascade;
        DependsOnViewport |= dependsOnViewport;
        return result;
    }

    private ContainerState GetState(Element element)
    {
        if (!_states.TryGetValue(element, out var state))
        {
            state = new ContainerState();
            _states.Add(element, state);
        }

        return state;
    }
}
