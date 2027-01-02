// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using HyperText.Css.Properties;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;

namespace HyperText.Layout.Boxes;

// Keeps the results of a box. Otherwise, nested tables and flexboxes would need a time that grows
// exponentially, because each of them lays out its content more than once.
internal sealed class LayoutCache
{
    private const int MaximumResultCount = 8;
    private const int MaximumSizeCount = 8;

    // The final result, or the last measured one before there is a final one
    private LayoutResult? _result;

    // The results for a box that can continue on another page, one for each of its fragments
    private List<LayoutResult>? _parts;

    // Results that only served to find a size. The newest is at the end.
    private List<LayoutResult>? _measuredResults;
    private List<MeasuredSizes>? _sizes;
    private MinMaxSizesResult? _constantSizes;

    public LayoutResult? LatestResult => _result;

    public LayoutResult? FinalResult => _result is { Space.IsMeasuring: false }
        ? _result
        : null;

    // Removes everything after a change of the style.
    public void Clear()
    {
        _result = null;
        _parts = null;
        _measuredResults = null;
        _sizes = null;
        _constantSizes = null;
    }

    // Removes everything except for the smallest and the largest width.
    public void ForgetResults()
    {
        _result = null;
        _parts = null;
        _measuredResults = null;
    }

    // Removes the smallest and the largest width.
    public void ForgetSizes()
    {
        _sizes = null;
        _constantSizes = null;
    }

    // Looks for a result that is also valid for this space. The geometry remains for the layout if
    // there is none.
    public LayoutResult? Find(LayoutBox box, ConstraintSpace space, ref BoxGeometry? geometry)
    {
        var result = !space.IsMeasuring && _result is not null
            ? FindFinal(box, space, ref geometry)
            : FindMeasured(box, space, ref geometry);
        return result is null
            ? null
            : Move(box, result, space);
    }

    // Finds the final result for an earlier width, at its place in this space. It is null if the
    // box cannot use the result there.
    public LayoutResult? FindOutdated(LayoutBox box, ConstraintSpace space)
    {
        return FinalResult is { } result && space.HasSameContext(result.Space)
            ? Move(box, result, space)
            : null;
    }

    public void Add(LayoutResult result)
    {
        _result = result;
        if (!result.Space.IsMeasuring)
        {
            return;
        }

        _measuredResults ??= [];
        if (_measuredResults.Count == MaximumResultCount)
        {
            _measuredResults.RemoveAt(0);
        }

        _measuredResults.Add(result);
    }

    // The same for one fragment of a box that can break. After a repeated layout, many fragments
    // are still on the same page.
    public LayoutResult? FindPart(LayoutBox box, ConstraintSpace space, BreakInput input, ref BoxGeometry? geometry)
    {
        var isSpecial = input.EarlyBreak is not null || input.SpannerPath is not null || input.Token is { IsRepeated: true };
        if (isSpecial || FindLastPart(input.Token) is not { } result)
        {
            return null;
        }

        var isBroken = _parts!.Count > 1 || result.FindBlockToken() is not null;
        var isUnchanged = CacheRules.HasSameSpace(box, result, space, ref geometry)
            || CacheRules.HasSameLastPart(box, result, space, input.Token, ref geometry);
        if (!isUnchanged || !CacheRules.IsPartValid(box, result, space, input.Token, isBroken))
        {
            return null;
        }

        // The box can also move within its formatting context.
        var movedResult = Move(box, result, space);
        return movedResult is not null && CacheRules.FitsAgain(box, result, movedResult, space, isBroken)
            ? movedResult
            : null;
    }

    public LayoutResult? FindLastPart(BlockBreakToken? token)
    {
        var index = token?.NextFragmentIndex ?? 0;
        return _parts is not null && index < _parts.Count
            ? _parts[index]
            : null;
    }

    public void AddPart(LayoutResult result, BlockBreakToken? token)
    {
        _parts ??= [];
        var index = token?.NextFragmentIndex ?? 0;
        if (index > _parts.Count)
        {
            // The first fragments belong to a layout that ignored the pages, so this one is not
            // necessary.
            return;
        }

        if (index == _parts.Count)
        {
            _parts.Add(result);
            return;
        }

        _parts[index] = result;
        if (result.FindBlockToken() is null)
        {
            _parts.RemoveRange(index + 1, _parts.Count - index - 1);
        }
    }

    public ReadOnlySpan<LayoutResult> GetParts()
    {
        return CollectionsMarshal.AsSpan(_parts);
    }

    // The last fragment that contains something of the box itself. Only content that hangs over its
    // end can be in further ones.
    public BoxFragment GetEndPart()
    {
        var index = _parts!.Count - 1;
        while (index > 0 && _parts[index].Box.Part!.PreviousToken is { IsAtBlockEnd: true })
        {
            index--;
        }

        return _parts[index].Box;
    }

    public LayoutUnit GetTotalBlockSize(CssWritingDirection direction)
    {
        var end = GetEndPart();
        return end.Part!.PreviousBlockSize + end.GetSize(direction).Block;
    }

    // The smallest and the largest width. They usually do not depend on the height at all.
    public MinMaxSizesResult? FindSizes(LayoutUnit blockSize, bool usesParentSize, ConstraintSpace space)
    {
        if (_constantSizes is not null)
        {
            return _constantSizes;
        }

        if (_sizes is null)
        {
            return null;
        }

        var parentSize = usesParentSize
            ? space.PercentageSize.Block
            : LayoutUnit.Zero;
        for (var i = _sizes.Count - 1; i >= 0; i--)
        {
            if (_sizes[i].BlockSize == blockSize && _sizes[i].ParentSize == parentSize)
            {
                return _sizes[i].Result;
            }
        }

        return null;
    }

    public void AddSizes(LayoutUnit blockSize, ConstraintSpace space, MinMaxSizesResult result)
    {
        if (!result.DependsOnBlockConstraints)
        {
            _constantSizes = result;
            return;
        }

        _sizes ??= [];
        if (_sizes.Count == MaximumSizeCount)
        {
            _sizes.RemoveAt(0);
        }

        _sizes.Add(new MeasuredSizes(blockSize, space.PercentageSize.Block, result));
    }

    private static LayoutResult? Move(LayoutBox box, LayoutResult result, ConstraintSpace space)
    {
        var oldSpace = result.Space;
        var hasSameOffsets = space.FlowOffset == oldSpace.FlowOffset
            && space.ExpectedBlockOffset == oldSpace.ExpectedBlockOffset
            && space.ForcedBlockOffset == oldSpace.ForcedBlockOffset;
        var hasSameMargins = space.MarginStrut == oldSpace.MarginStrut;
        var hasSameFloats = space.ExclusionSpace.HasSameAreas(oldSpace.ExclusionSpace);
        var blockOffset = result.BlockOffset;
        var distance = LayoutUnit.Zero;
        var endMargins = result.EndMarginStrut;
        var isIndependent = result.Fragment.IsFormattingContextRoot;
        var isUnchanged = hasSameOffsets && hasSameMargins && hasSameFloats;
        if (!isIndependent
            && (!isUnchanged || space.ClearanceOffset != oldSpace.ClearanceOffset)
            && !CacheRules.CanMove(box, result, space, ref blockOffset, ref distance, ref endMargins))
        {
            return null;
        }

        return isUnchanged && box.Kind is not LayoutBoxKind.TableRow
            ? result
            : new LayoutResult(result, space, endMargins, blockOffset, distance);
    }

    private static bool IsValid(LayoutBox box, LayoutResult result, ConstraintSpace space, ref BoxGeometry? geometry)
    {
        return CacheRules.HasSameSize(box, result, space, ref geometry)
            && (result.LayoutNumber == box.Tree.LayoutNumber || !CacheRules.DependsOnOrder(box, result));
    }

    private LayoutResult? FindFinal(LayoutBox box, ConstraintSpace space, ref BoxGeometry? geometry)
    {
        return IsValid(box, _result!, space, ref geometry)
            ? _result
            : null;
    }

    private LayoutResult? FindMeasured(LayoutBox box, ConstraintSpace space, ref BoxGeometry? geometry)
    {
        if (_measuredResults is null)
        {
            return null;
        }

        for (var i = _measuredResults.Count - 1; i >= 0; i--)
        {
            var result = _measuredResults[i];
            if (!IsValid(box, result, space, ref geometry))
            {
                continue;
            }

            _measuredResults.RemoveAt(i);
            _measuredResults.Add(result);
            return result;
        }

        return null;
    }

    private readonly struct MeasuredSizes
    {
        public LayoutUnit BlockSize { get; }

        public LayoutUnit ParentSize { get; }

        public MinMaxSizesResult Result { get; }

        public MeasuredSizes(LayoutUnit blockSize, LayoutUnit parentSize, MinMaxSizesResult result)
        {
            BlockSize = blockSize;
            ParentSize = parentSize;
            Result = result;
        }
    }
}
