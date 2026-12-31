// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Floats;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Inline;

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

    // Whether the element has its edges in each line, and not only in the first and in the last
    // one.
    private static bool HasClonedEdges(InlineItem item)
    {
        return item.Style.Border.BoxDecorationBreak is CssValueKeyword.Clone;
    }

    // Leaves room for the start edges of the elements that continue from the line before.
    private void AddClonedEdges()
    {
        _clonedStartSize = LayoutUnit.Zero;
        foreach (var item in _content.FindOpenTags(_current.Item))
        {
            if (!HasClonedEdges(item))
            {
                continue;
            }

            AllowsScores = false;
            var part = new LinePart(item, item.Start, item.End, false, false, false);
            if (ComputeEdges(item, _space, part))
            {
                _clonedStartSize += part.InlineSize;
            }
        }

        _position += _clonedStartSize;
        UpdateAvailableWidth();
        FindClonedEndSize();
    }

    private void FindClonedEndSize()
    {
        _clonedEndSize = LayoutUnit.Zero;
        if (!_content.HasClonedEdges)
        {
            return;
        }

        foreach (var item in _content.FindOpenTags(_current.Item))
        {
            if (HasClonedEdges(item))
            {
                _clonedEndSize += ComputeEndSize(_space, item.Style);
            }
        }
    }

    private void HandleOpenTag(InlineItem item)
    {
        var part = AddItem(item);
        AllowsScores &= !HasClonedEdges(item);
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
            if (HasClonedEdges(item))
            {
                _clonedEndSize += ComputeEndSize(_space, item.Style);
            }
        }

        // Even if wrapping starts here, the text before does not allow a break at its end. Chromium
        // intends to allow the break, but compares the wrong item and never does.
        SetStyle(item.Style);
        MoveAfter(item);
    }

    private void HandleCloseTag(InlineItem item)
    {
        var part = AddItem(item);
        part.InlineSize = ComputeEndSize(_space, item.Style);
        _position += part.InlineSize;
        part.CreatesLine |= !item.IsEmpty;
        if (HasClonedEdges(item))
        {
            _clonedEndSize -= part.InlineSize;
        }

        var wrapped = _wraps;
        SetStyle(_content.GetOuterStyle(item));
        MoveAfter(item);
        if (_line.Parts.Count < 2)
        {
            return;
        }

        // The end tag belongs to the text before it, so an opportunity for a break moves behind it.
        var previous = _line.Parts[^2];
        if (previous.Item.Node is LayoutBlock { IsCombinedText: true })
        {
            part.CanBreakAfter = previous.CanBreakAfter;
            return;
        }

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
        if (_state is LineState.Continue && remainingWidth < LayoutUnit.Zero && (_parent is null || _wraps))
        {
            var index = _current.Item;
            HandleOverflow();
            if (!_line.HasOverflow || index != _current.Item)
            {
                return;
            }

            // The line does not have another opportunity. The box still fits if its margin is
            // negative.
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
        var isInitialLetter = item.Kind is InlineItemKind.InitialLetter;
        if ((_root._mode is LineBreakMode.Content && !IsMeasuring) || isInitialLetter)
        {
            var usesInlineBlockBaseline = item.Style.Geometry.BaselineSource is CssValueKeyword.Auto;
            part.Result = AtomicInlines.Layout(item.Box, _content.Block, _space, usesInlineBlockBaseline);
            if (isInitialLetter)
            {
                AddOverhang(part);
            }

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

    // See https://drafts.csswg.org/css-inline-3/#initial-letter-inline-position.
    private void AddOverhang(LinePart part)
    {
        var overhang = InitialLetters.FindOverhang(part.Result!.Box, _content.Fonts);
        var margins = part.Margins;
        if (_space.Direction.IsRightToLeft)
        {
            margins.InlineEnd += overhang.InlineEnd;
        }
        else
        {
            margins.InlineStart += overhang.InlineStart;
        }

        part.Margins = margins;
    }

    private bool CanBreakAfterAtomic(InlineItem item)
    {
        if (!_wraps)
        {
            return false;
        }

        if (item.Node is not LayoutBlock { IsCombinedText: true } combinedText)
        {
            return item.End == _text.Length || !_content.KeepsImagesTogether || _mode is LineBreakMode.Content || !item.IsImage;
        }

        // The characters are a part of the text in this regard, although they have a box of their
        // own.
        var textAfter = GetCharacter(item.End) == InlineItemsBuilder.ObjectReplacement && FindAtomicAfter(item) is { Node: LayoutBlock { IsCombinedText: true } next }
            ? next.InlineContent.Text
            : _text[item.End..];
        return IsBreakable(combinedText.InlineContent.Text, textAfter);
    }

    private void MeasureBox(InlineItem item, LinePart part)
    {
        // The outermost object collects the results, and the mode of an inner line only affects the
        // end of that line.
        if (_root is { _mode: LineBreakMode.MaximumSize, MaximumSizes: not null })
        {
            part.InlineSize = _root.MaximumSizes[item.Index];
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
        if (_root._mode is not LineBreakMode.MinimumSize)
        {
            part.InlineSize = result.Sizes.Maximum + margins;
            return;
        }

        part.InlineSize = result.Sizes.Minimum + margins;
        _root.DependsOnBlockConstraints |= result.DependsOnBlockConstraints;
        _root.MaximumSizes ??= new LayoutUnit[_items.Count];
        _root.MaximumSizes[item.Index] = result.Sizes.Maximum + margins;
    }

    // Goes on with a box that started on an earlier page. The text after it is already there or in
    // another line.
    private void ContinueBox(BlockBreakToken token)
    {
        var item = CurrentItem;
        if (item.Kind is InlineItemKind.Float)
        {
            HandleFloat(item, token);
        }
        else
        {
            HandleBlockInInline(item, token);
        }

        _line.IsEmpty = true;
        _line.EndItem = _current.Item;
        _line.AvailableWidth = _availableWidth;
        _line.Width = _position;
        _line.Offset = new FlowOffset(_opportunity.Left, _opportunity.BlockOffset);
    }

    // A block within an inline element is alone in its line. The token is null unless the block
    // started on an earlier page.
    private void HandleBlockInInline(InlineItem item, BlockBreakToken? token)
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
            var result = item.Box.Layout(CreateBlockSpace(), new BreakInput(token, null, null, SpannerPath?.FindInside(item.Box)));
            _line.BlockInInline = result;
            if (result.Status is not LayoutStatus.Success)
            {
                _state = LineState.Done;
                return;
            }

            part.InlineSize = result.Fragment.GetSize(_space.Direction).Inline;
            part.CreatesLine = !result.IsSelfCollapsing;
            part.Result = result;
            if (result.FindBlockToken() is { IsAtBlockEnd: false } nextToken && _start is not { IsInParallelFlow: true })
            {
                // The next line starts with the rest of the block.
                _blockToken = nextToken;
            }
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
        if (_blockToken is null)
        {
            MoveAfter(item);
        }

        _state = LineState.Done;
    }

    // A line always follows after a block in an inline element, but can be empty. The layout only
    // finds out later whether it is, and then requests the end of exactly this line.
    private ConstraintSpace CreateBlockSpace()
    {
        const TextBoxTrims EndTrims = TextBoxTrims.End | TextBoxTrims.LineEnd;
        var trims = _space.TextBoxTrims;
        if ((trims & EndTrims) is TextBoxTrims.None)
        {
            return _space;
        }

        var space = _space.Clone();
        space.TextBoxTrims = trims.HasFlag(TextBoxTrims.LineEnd)
            ? trims & ~TextBoxTrims.LineEnd
            : trims & ~(TextBoxTrims.End | TextBoxTrims.ColumnEnd);
        return space;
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

    // The token is null unless the box started on an earlier page or had to wait for this one.
    private void HandleFloat(InlineItem item, BlockBreakToken? token)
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

        if (_parent is not null)
        {
            // The box finds its place when the outer line is complete.
            part.HasWaitingFloats = true;
            return;
        }

        if (index < _leadingFloats.EndItem && _leadingFloatIndex < _leadingFloats.Floats.Count)
        {
            part.Float = _leadingFloats.Floats[_leadingFloatIndex];
            part.ExclusionSpaceBeforeFloat = ExclusionSpace;
            _leadingFloatIndex++;
            return;
        }

        // A box that does not fit beside the line waits until the end of the line, and then moves
        // below it.
        var box = item.Box;
        var placement = CreateFloatPlacement(_content.Block, box, _space, _opportunity.BlockOffset);
        placement.Token = token;
        if (HasWaitingFloats || (token is null && !FitsBesideLine(box, placement)))
        {
            part.HasWaitingFloats = true;
            return;
        }

        part.ExclusionSpaceBeforeFloat = ExclusionSpace;
        var exclusionSpace = ExclusionSpace;
        part.Float = placement.Place(ref exclusionSpace);
        ExclusionSpace = exclusionSpace;
        if (!part.Float.Value.IsOnNextPage)
        {
            UpdateOpportunity();
        }
    }

    // Prepares finding a place for a floating box that is not above the given offset.
    public static FloatPlacement CreateFloatPlacement(LayoutBlock block, LayoutBox box, ConstraintSpace space, LayoutUnit blockOffset)
    {
        var percentageSize = box.Kind is LayoutBoxKind.Replaced
            ? space.ReplacedChildPercentageSize
            : space.PercentageSize;
        var origin = new FlowOffset(space.FlowOffset.Line, blockOffset);
        return new FloatPlacement(box, block, space.Direction, origin, space.AvailableSize, percentageSize)
        {
            Page = space.Fragmentainer?.Move(-space.ExpectedBlockOffset),
            SharesAnnotationSpace = space.SharesAnnotationSpace,
        };
    }

    private bool FitsBesideLine(LayoutBox box, FloatPlacement placement)
    {
        var size = placement.MeasureInlineSize();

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
        _opportunity = new LineOpportunity(area, _space.FlowOffset.Line, _space.AvailableSize.Inline, isRightToLeft, _opportunity.LineHeight);
        UpdateAvailableWidth();
    }
}
