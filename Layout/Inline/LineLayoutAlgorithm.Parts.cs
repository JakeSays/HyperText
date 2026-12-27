// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Styles;
using Std.Html.Layout.Text;

namespace Std.Html.Layout.Inline;

// Puts the parts of a line beside each other.
internal sealed partial class LineLayoutAlgorithm
{
    private void AddParts(LineInfo line)
    {
        var children = _builder.Children;
        var state = _boxes.Begin(line.Style, line.IsEmpty, _isQuirky, children);
        if (_isQuirky && line.Style.Box.Display.IsListItem)
        {
            // An element that started on an earlier line loses the height of its own lines here, as in Chromium.
            state.AddTextMetrics(line.Style);
        }

        foreach (var part in line.Parts)
        {
            state = AddPart(part, state);
        }

        _boxes.End(_space, children);
        if (!_content.NeedsBidi || children.Count == 0)
        {
            return;
        }

        _boxes.PrepareReordering(children);
        Reorder(line);
        _boxes.UpdateAfterReordering(children);
    }

    private InlineBoxState AddPart(LinePart part, InlineBoxState state)
    {
        var item = part.Item;
        var children = _builder.Children;
        switch (item.Kind)
        {
            case InlineItemKind.Text:
                AddText(part, state);
                return state;
            case InlineItemKind.Control:
                if (item.IsGeneratedBreak || part.Length == 0)
                {
                    return state;
                }

                if (_isQuirky && state.Metrics.IsEmpty && state.Pending.Count == 0)
                {
                    state.EnsureTextMetrics(item.Style);
                }

                children.Add(LineChild.CreateText(part, part.Shape, state.TextTop, part.InlineSize, state.TextHeight));
                return state;
            case InlineItemKind.OpenTag:
                return OpenElement(_boxes, item, part, children);
            case InlineItemKind.CloseTag:
                if (_isQuirky && !item.IsEmpty)
                {
                    state.EnsureTextMetrics();
                }

                return _boxes.Close(_space, children);
            case InlineItemKind.Atomic:
                return AddAtomicBox(part);
            case InlineItemKind.BlockInInline:
                AddBlock(part);
                return state;
            case InlineItemKind.Float:
                children.Add(LineChild.CreateFloat(item, part.Float));
                _hasFloats = true;
                _hasRelativeBoxes |= item.Style.IsRelative;
                return state;
            case InlineItemKind.Absolute:
                children.Add(LineChild.CreateAbsolute(item));
                _hasAbsoluteBoxes = true;
                return state;
            case InlineItemKind.ListMarker:
                if (_isQuirky)
                {
                    _boxes.Line.EnsureTextMetrics();
                }

                return state;
            case InlineItemKind.BidiControl:
                children.Add(LineChild.CreateMark(item));
                return state;
            default:
                throw new InvalidOperationException($"The kind {item.Kind} is not defined.");
        }
    }

    private void AddText(LinePart part, InlineBoxState state)
    {
        if (part.Length == 0)
        {
            return;
        }

        if (_isQuirky)
        {
            state.EnsureTextMetrics(part.Item.Style);
        }

        if (state.CountsAllFonts)
        {
            state.AddFonts(part.Shape!);
        }

        var hyphenSize = part.IsHyphenated
            ? part.Hyphen!.InlineSize
            : LayoutUnit.Zero;
        var children = _builder.Children;
        children.Add(LineChild.CreateText(part, part.Shape, state.TextTop, part.InlineSize - hyphenSize, state.TextHeight));
        if (part.IsHyphenated)
        {
            children.Add(LineChild.CreateGeneratedText(part.Item, part.Hyphen!, state.TextTop, state.TextHeight));
        }
    }

    private InlineBoxState AddAtomicBox(LinePart part)
    {
        var item = part.Item;
        var children = _builder.Children;
        var state = _boxes.Open(item, part, children);
        var metrics = AtomicInlines.GetMetrics(part.Result!.Box, _space.Direction, part.Margins, _boxes.HasCentralBaseline);
        state.Unite(metrics);
        var offset = new LogicalOffset(part.Margins.InlineStart + part.SpacingBefore, part.Margins.BlockStart - metrics.Ascent);
        children.Add(LineChild.CreateBox(item, part.Result, offset, part.InlineSize));
        _hasRelativeBoxes |= item.Style.IsRelative;
        return _boxes.Close(_space, children);
    }

    // The block is the only content of the line, so the line takes over its results.
    private void AddBlock(LinePart part)
    {
        var result = part.Result!;
        var children = _builder.Children;
        _builder.Size = new LogicalSize(result.Fragment.GetSize(_space.Direction).Inline, _builder.Size.Block);
        if (!result.IsSelfCollapsing)
        {
            _boxes.AddBlock(AtomicInlines.GetMetrics(result.Box, _space.Direction, default, _boxes.HasCentralBaseline), children);
        }

        _builder.EndMarginStrut = result.EndMarginStrut;
        _builder.ExclusionSpace = result.ExclusionSpace;
        _builder.AdjoiningObjects = result.AdjoiningObjects;
        _builder.MayHaveDescendantAboveStart |= result.Fragment.MayHaveDescendantAboveStart;
        children.Add(LineChild.CreateBox(part.Item, result, default, part.InlineSize));
    }

    // Puts the parts into their order on the screen, if some of them are from right to left.
    private void Reorder(LineInfo line)
    {
        var children = _builder.Children;
        var levels = new byte[children.Count];

        // The start of an element moves with the part after it.
        var nextLevel = line.BaseBidiLevel;
        for (var i = children.Count - 1; i >= 0; i--)
        {
            var child = children[i];
            if (!child.IsOpaqueForReordering)
            {
                nextLevel = child.HasOnlyDirectionlessSpaces
                    ? line.BaseBidiLevel
                    : child.BidiLevel!.Value;
            }

            levels[i] = nextLevel;
        }

        var order = BidiAlgorithm.FindVisualOrder(levels);
        var sorted = new LineChild[children.Count];
        for (var i = 0; i < sorted.Length; i++)
        {
            sorted[i] = children[order[i]];
        }

        children.Clear();
        children.AddRange(sorted);
    }
}
