// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using Std.Html.Css;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Floats;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Sizing;
using Std.Html.Layout.Styles;
using Std.Html.Style;

namespace Std.Html.Layout.Inline;

// Boxes and elements in a line.
internal sealed partial class LineBreaker
{
    // Computes the edges of an element in a line. Returns false if the element does not have any.
    public static bool ComputeEdges(InlineItem item, ConstraintSpace space, LinePart part)
    {
        var style = item.Style;
        if (!item.NeedsFragment || (!style.HasBorder && !style.HasMarginOrPadding))
        {
            return false;
        }

        // In a line, the top of the letters is always the start of the block.
        var isFlipped = style.Direction.HasFlippedLines;
        part.Borders = BoxEdges.ComputeBorders(style).FlipBlock(isFlipped);
        part.Padding = BoxEdges.ComputePadding(space, style).FlipBlock(isFlipped);
        part.Margins = BoxEdges.ComputeOwnMargins(space, style).FlipBlock(isFlipped);
        part.InlineSize = part.Margins.InlineStart + part.Borders.InlineStart + part.Padding.InlineStart;
        return true;
    }

    private static LayoutUnit ComputeEndSize(ConstraintSpace space, ComputedStyle style)
    {
        return BoxEdges.ComputeOwnMargins(space, style).InlineEnd
            + BoxEdges.ComputeBorders(style).InlineEnd
            + BoxEdges.ComputePadding(space, style).InlineEnd;
    }

    private void HandleOpenTag(InlineItem item)
    {
        var part = AddItem(item);
        if (ComputeEdges(item, _space, part))
        {
            // A negative margin can make room again.
            if (part.InlineSize < LayoutUnit.Zero
                && _state is LineState.Trailing
                && _position > AvailableWidthToFit
                && _position + part.InlineSize <= AvailableWidthToFit)
            {
                _state = LineState.Continue;
            }

            _position += part.InlineSize;
            part.CreatesLine |= !item.IsEmpty;
        }

        // Even if wrapping starts here, the text before does not allow a break at its end. Chromium intends to allow the break,
        // but compares the wrong item and never does.
        SetStyle(item.Style);
        MoveAfter(item);
    }

    private void HandleCloseTag(InlineItem item)
    {
        var part = AddItem(item);
        part.InlineSize = ComputeEndSize(_space, item.Style);
        _position += part.InlineSize;
        part.CreatesLine |= !item.IsEmpty;
        var wrapped = _wraps;
        SetStyle(item.Node.Parent!.Style);
        MoveAfter(item);
        if (_line.Parts.Count < 2)
        {
            return;
        }

        // The end tag belongs to the text before it, so an opportunity for a break moves behind it.
        var previous = _line.Parts[^2];
        if (previous.CanBreakAfter)
        {
            previous.CanBreakAfter = false;
            part.CanBreakAfter = true;
            return;
        }

        var isAfterSpace = part.End > 0 && IsSpace(_text[part.End - 1]);
        if (wrapped)
        {
            part.CanBreakAfter = IsSpace(GetCharacter(part.End))
                && (!_style.BreaksOnlyAfterSpaces || isAfterSpace)
                && !IsBeforeOpenTag();
        }
        else if (_wraps && !isAfterSpace)
        {
            part.CanBreakAfter = _finder.IsBreakable(part.End);
        }
    }

    private bool IsBeforeOpenTag()
    {
        var index = _current.Item;
        while (index < _items.Count && _items[index].Kind is InlineItemKind.BidiControl)
        {
            index++;
        }

        return index < _items.Count && _items[index].Kind is InlineItemKind.OpenTag;
    }

    private void HandleAtomic(InlineItem item)
    {
        var remainingWidth = RemainingWidth;
        var ignoresOverflow = false;
        if (_state is LineState.Continue && remainingWidth < LayoutUnit.Zero)
        {
            var index = _current.Item;
            HandleOverflow();
            if (!_line.HasOverflow || index != _current.Item)
            {
                return;
            }

            // The line does not have another opportunity. The box still fits if its margin is negative.
            ignoresOverflow = true;
        }

        var part = AddItem(item);
        var direction = _space.Direction;
        part.Margins = BoxEdges.ComputeMargins(item.Style, _space.MarginPercentageBase, direction.LineDirection);
        if (ignoresOverflow)
        {
            if (part.Margins.InlineSum >= remainingWidth)
            {
                _line.Parts.RemoveAt(_line.Parts.Count - 1);
                return;
            }

            _state = LineState.Continue;
            _line.HasOverflow = false;
        }

        RemoveHyphen();
        if (_mode is LineBreakMode.Content && !IsMeasuring)
        {
            var usesInlineBlockBaseline = item.Style.Geometry.BaselineSource is CssValueKeyword.Auto;
            part.Result = AtomicInlines.Layout(item.Box, _content.Block, _space, usesInlineBlockBaseline);
            part.InlineSize = part.Result.Fragment.GetSize(direction).Inline + part.Margins.InlineSum;
        }
        else
        {
            MeasureBox(item, part);
        }

        part.CreatesLine = true;
        part.CanBreakAfter = CanBreakAfterAtomic(item);
        _position += part.InlineSize;
        _trailingSpace = TrailingSpaceState.None;
        MoveAfter(item);
    }

    private bool CanBreakAfterAtomic(InlineItem item)
    {
        if (!_wraps)
        {
            return false;
        }

        return item.End == _text.Length || !_content.KeepsImagesTogether || _mode is LineBreakMode.Content || !item.IsImage;
    }

    private void MeasureBox(InlineItem item, LinePart part)
    {
        if (_mode is LineBreakMode.MaximumSize && MaximumSizes is not null)
        {
            part.InlineSize = MaximumSizes[item.Index];
            return;
        }

        var box = item.Box;
        var blockStyle = _content.Block.Style;
        var builder = new ConstraintSpaceBuilder(blockStyle, box.Style, box.Tree, true, true)
        {
            AvailableBlockSize = _space.AvailableSize.Block,
            PercentageBlockSize = box.Kind is LayoutBoxKind.Replaced
                ? _space.ReplacedChildPercentageBlockSize
                : _space.PercentageSize.Block,
        };
        var result = BoxSizes.ComputeContribution(blockStyle, box, builder.Build());
        var margins = part.Margins.InlineSum;
        if (_mode is not LineBreakMode.MinimumSize)
        {
            part.InlineSize = result.Sizes.Maximum + margins;
            return;
        }

        part.InlineSize = result.Sizes.Minimum + margins;
        DependsOnBlockConstraints |= result.DependsOnBlockConstraints;
        MaximumSizes ??= new LayoutUnit[_items.Count];
        MaximumSizes[item.Index] = result.Sizes.Maximum + margins;
    }

    // A block within an inline element is alone in its line.
    private void HandleBlockInInline(InlineItem item)
    {
        if (_line.Parts.Count > 0)
        {
            _needsVisibleLastLine = false;
            HandleForcedBreak(null);
            return;
        }

        var part = AddItem(item);
        if (_mode is LineBreakMode.Content)
        {
            var result = item.Box.Layout(_space);
            _line.BlockInInline = result;
            if (result.Status is not LayoutStatus.Success)
            {
                _state = LineState.Done;
                return;
            }

            part.InlineSize = result.Fragment.GetSize(_space.Direction).Inline;
            part.CreatesLine = !result.IsSelfCollapsing;
            part.Result = result;
        }
        else
        {
            MeasureBox(item, part);
        }

        _position += part.InlineSize;
        _line.IsBlockInInline = true;
        _line.HasForcedBreak = true;
        _hasForcedBreak = true;
        _trailingSpace = TrailingSpaceState.None;
        MoveAfter(item);
        _state = LineState.Done;
    }

    private void HandleAbsolute(InlineItem item)
    {
        var part = AddItem(item);
        if (_line.Parts.Count >= 2)
        {
            var previous = _line.Parts[^2];
            var isAfterEmptyText = previous.Item.Kind is InlineItemKind.Text && previous.Length == 0;
            part.CanBreakAfter = previous.CanBreakAfter
                || (isAfterEmptyText && _wraps && _finder.IsBreakable(part.End));
        }

        MoveAfter(item);
    }

    private void HandleFloat(InlineItem item)
    {
        var index = _current.Item;
        var part = AddItem(item);
        if (!part.CreatesLine)
        {
            part.CanBreakAfter = _wraps;
        }

        MoveAfter(item);
        if (IsMeasuring || _mode is not LineBreakMode.Content)
        {
            return;
        }

        if (index < _leadingFloats.EndItem && _leadingFloatIndex < _leadingFloats.Floats.Count)
        {
            part.Float = _leadingFloats.Floats[_leadingFloatIndex];
            part.ExclusionSpaceBeforeFloat = ExclusionSpace;
            _leadingFloatIndex++;
            return;
        }

        // A box that does not fit beside the line waits until the end of the line, and then moves below it.
        var box = item.Box;
        if (HasWaitingFloats || !FitsBesideLine(box))
        {
            part.HasWaitingFloats = true;
            return;
        }

        part.ExclusionSpaceBeforeFloat = ExclusionSpace;
        var exclusionSpace = ExclusionSpace;
        var origin = new FlowOffset(_space.FlowOffset.Line, _opportunity.BlockOffset);
        part.Float = FloatPlacement.Place(
            box,
            _content.Block,
            _space.Direction,
            origin,
            _space.AvailableSize,
            FindPercentageSize(box),
            ref exclusionSpace);
        ExclusionSpace = exclusionSpace;
        UpdateOpportunity();
    }

    private LogicalSize FindPercentageSize(LayoutBox box)
    {
        return box.Kind is LayoutBoxKind.Replaced
            ? _space.ReplacedChildPercentageSize
            : _space.PercentageSize;
    }

    private bool FitsBesideLine(LayoutBox box)
    {
        var size = FloatPlacement.MeasureInlineSize(box, _content.Block, _space.Direction, _space.AvailableSize, FindPercentageSize(box));

        // The end tags that follow also need room.
        for (var i = _current.Item; i < _items.Count; i++)
        {
            if (_items[i].Kind is InlineItemKind.CloseTag)
            {
                size += ComputeEndSize(_space, _items[i].Style);
            }
            else if (_items[i].Kind is InlineItemKind.OpenTag || !_items[i].IsEmpty)
            {
                break;
            }
        }

        var usedSize = _position + size;
        var availableSize = _opportunity.AvailableFloatSize.AddPart();
        var blockOffset = _opportunity.BlockOffset;
        return (usedSize <= availableSize || usedSize - FindTrailingSpaceWidth() <= availableSize)
            && ExclusionSpace.LastFloatStart <= blockOffset
            && ExclusionSpace.GetClearance(box.Style.GetClearSides(_space.Direction.IsRightToLeft)) <= blockOffset;
    }

    // Finds the room for the line again after the floating boxes beside it changed.
    private void UpdateOpportunity()
    {
        var isRightToLeft = _space.Direction.IsRightToLeft;
        var origin = new FlowOffset(_space.FlowOffset.Line, _opportunity.BlockOffset);
        var area = ExclusionSpace.FindOpportunity(origin, _space.AvailableSize.Inline, isRightToLeft, LayoutUnit.Zero);
        _opportunity = new LineOpportunity(area, _space.FlowOffset.Line, _space.AvailableSize.Inline, isRightToLeft);
        UpdateAvailableWidth();
    }
}
