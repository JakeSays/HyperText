// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using HyperText.Css;
using HyperText.Css.Selectors;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Layout.Blocks;
using HyperText.Layout.Forms;
using HyperText.Layout.Lists;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Anchors;
using HyperText.Style.Selectors;
using HyperText.Style.Values;

namespace HyperText.Layout.Boxes;

// The scroll buttons, the scroll marks, and the boxes with the marks.
internal sealed partial class LayoutTreeBuilder
{
    // Creates the scroll mark of an element, which waits for the box of its group. The counters are
    // those at the start of the element.
    private void AddScrollMark(Element element, ElementStyle elementStyle, LayoutNode node)
    {
        if (elementStyle.FindPseudoElement(CssPseudoElement.ScrollMarker) is { } style && HasBox(style))
        {
            var mark = CreateScrollPart(element, style, CssPseudoElement.ScrollMarker, null);
            GetScrollParts(node).Mark = mark;
            MarkScrollAnchor(node, mark);
        }
    }

    // Creates the marks for all columns that the last layout had.
    private void AddColumnMarks(Element element, ElementStyle elementStyle, LayoutNode node)
    {
        if (!elementStyle.HasColumnMarks || LayoutFieldset.FindContentBox(node) is not LayoutBlock { ColumnContent: not null })
        {
            return;
        }

        // Something has to count the columns after the layout, even if the marks are still missing.
        _tree.HasScrollParts = true;
        foreach (var part in elementStyle.PseudoElements)
        {
            if (part is { Owner: CssPseudoElement.Column, PseudoElement: CssPseudoElement.ScrollMarker } && HasBox(part.Style))
            {
                var index = int.Parse(part.Name, CultureInfo.InvariantCulture);
                GetScrollParts(node).ColumnMarks.Add(CreateScrollPart(element, part.Style, CssPseudoElement.ScrollMarker, index));
            }
        }
    }

    // Creates the empty box for the marks in an element. Only the root element and elements that
    // scroll have one.
    private void AddScrollMarkGroup(Element element, ElementStyle elementStyle, LayoutNode node)
    {
        if (!ScrollMarkGroup.Exists(elementStyle.Style)
            || LayoutFieldset.FindContentBox(node) is not { } box
            || !(box.IsScrollContainer || box.IsDocumentElement)
            || elementStyle.FindPseudoElement(CssPseudoElement.ScrollMarkerGroup) is not { Box.Display.IsNone: false } style)
        {
            return;
        }

        // The type of box is always one that is a block.
        if (CreateNode(element, style, CssPseudoElement.ScrollMarkerGroup) is LayoutBlock group)
        {
            GetScrollParts(node).Group = group;
            MarkScrollAnchor(node, group);
        }
    }

    private void AddScrollButtons(Element element, ElementStyle elementStyle, LayoutNode node)
    {
        foreach (var part in ScrollControl.Buttons)
        {
            if (elementStyle.FindPseudoElement(part) is { } style && HasBox(style))
            {
                var button = CreateScrollPart(element, style, part, null);
                GetScrollParts(node).Buttons.Add(button);
                MarkScrollAnchor(node, button);
            }
        }
    }

    // The buttons of an element with "display: contents" follow after its content.
    private void AddButtonsWithoutBox(Element element, ElementStyle elementStyle, AttachContext context)
    {
        foreach (var part in ScrollControl.Buttons)
        {
            if (elementStyle.FindPseudoElement(part) is { } style && HasBox(style))
            {
                context.Add(CreateScrollPart(element, style, part, null));
            }
        }
    }

    // Puts the group in front of the element if the style contains the word "before".
    private static void AttachPrecedingParts(LayoutNode node, AttachContext context)
    {
        if (node.ScrollParts?.Group is { } group && ScrollMarkGroup.IsBefore(node.Style))
        {
            context.Add(group);
        }
    }

    private static void AttachFollowingParts(LayoutNode node, AttachContext context)
    {
        if (node.ScrollParts is not { } parts)
        {
            return;
        }

        foreach (var button in parts.Buttons)
        {
            context.Add(button);
        }

        if (parts.Group is not null && !ScrollMarkGroup.IsBefore(node.Style))
        {
            context.Add(parts.Group);
        }
    }

    // Puts all marks in the content of an element into its group.
    private static void FillScrollMarkGroup(LayoutNode node)
    {
        if (node.ScrollParts is not { Group: { } group } parts || node is not LayoutContainer container)
        {
            return;
        }

        CollectScrollMarks(container, parts.GroupMarks, false, false);
        var context = new AttachContext(group);
        foreach (var mark in parts.GroupMarks)
        {
            (mark.Node as LayoutBox)?.ForgetContainer();
            context.Add(mark.Node);
        }
    }

    // The marks in an element with a group of its own are only in that one.
    private static void CollectScrollMarks(LayoutContainer container, List<AttachedScrollMark> output, bool containsAbsoluteBoxes, bool containsFixedBoxes)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        containsAbsoluteBoxes |= container.ContainsAbsoluteBoxes;
        containsFixedBoxes |= container.ContainsFixedBoxes;
        foreach (var child in container.Children)
        {
            // Such a box does not move together with the content.
            var containsChild = child.Style.IsFixed
                ? containsFixedBoxes
                : containsAbsoluteBoxes;
            var isOutside = child.IsAbsolute && !containsChild;
            if (isOutside || child.PseudoElement is CssPseudoElement.ScrollMarkerGroup)
            {
                continue;
            }

            if (child.ScrollParts?.Mark is { } mark)
            {
                output.Add(new AttachedScrollMark(mark, child));
            }

            if (child is LayoutContainer inner && child.ScrollParts?.Group is null)
            {
                CollectScrollMarks(inner, output, containsAbsoluteBoxes, containsFixedBoxes);
            }
        }

        foreach (var mark in container.ScrollParts?.ColumnMarks ?? [])
        {
            output.Add(new AttachedScrollMark(mark, LayoutFieldset.FindContentBox(container)!));
        }
    }

    // Unlike "::before", these parts also exist with an empty text.
    private static bool HasBox(ComputedStyle style)
    {
        return !style.Box.Display.IsNone && style.Rare.Content is not CssKeywordValue { Keyword: CssValueKeyword.None or CssValueKeyword.Normal };
    }

    private ScrollParts GetScrollParts(LayoutNode node)
    {
        _tree.HasScrollParts = true;
        return node.ScrollParts ??= new ScrollParts();
    }

    // The element is always the default anchor of an absolute part.
    private void MarkScrollAnchor(LayoutNode node, LayoutNode part)
    {
        _tree.HasAnchors |= part.IsAnchor;
        if (part.IsAbsolute && AnchorNames.FindDefaultAnchor(part.Style.Rare, part.PseudoElement) is DefaultAnchorKind.Element)
        {
            node.IsImplicitAnchor = true;
            _tree.HasAnchors = true;
        }
    }

    private LayoutNode CreateScrollPart(Element element, ComputedStyle style, CssPseudoElement part, int? columnIndex)
    {
        // The user has to be able to click on it, so it always needs a box.
        var usedStyle = style.Box.Display.IsContents
            ? _tree.CreateAnonymousStyle(style, StyleDisplay.Inline)
            : style;
        var node = CreateNode(element, usedStyle, part);
        _tree.HasScrollParts = true;
        node.ColumnIndex = columnIndex;
        _tree.HasAnchors |= node.IsAnchor;
        if (node is not LayoutContainer container)
        {
            return node;
        }

        // Quotation marks are only visible in the group, so they do not count for the content of
        // the element.
        var quoteDepth = _quoteDepth;
        var origin = new CounterOrigin(element, part);
        if (ScrollControl.IsButton(part))
        {
            // Buttons cannot change a counter. Unlike the element "button", an empty one has the
            // usual baseline.
            (node as LayoutBlock)?.Traits = new FieldTraits { Alignment = ContentAlignment.SafeCenter };
            AddContentParts(style.Rare.Content, origin, usedStyle, new AttachContext(container));
        }
        else
        {
            _counters.Enter(origin, style);
            AddContentParts(style.Rare.Content, origin, usedStyle, new AttachContext(container));
            _counters.Leave(origin, style);
        }

        _quoteDepth = quoteDepth;
        return node;
    }
}
