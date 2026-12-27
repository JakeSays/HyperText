// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using Std.Html.Layout.Geometry;

namespace Std.Html.Layout.Floats;

// The floating boxes of a formatting context up to some point of the layout. A space never changes: adding a box creates
// another one. The spaces share their list as long as the boxes are equal.
internal sealed class ExclusionSpace
{
    public static readonly ExclusionSpace Empty = new([], 0);

    private readonly List<ExclusionArea> _areas;
    private readonly int _count;
    private LayoutUnit _leftEnd = LayoutUnit.Minimum;
    private LayoutUnit _rightEnd = LayoutUnit.Minimum;

    // Costs time to create, so it moves on to the next space.
    private ExclusionGeometry? _geometry;

    public bool IsEmpty => _count == 0;

    // A floating box cannot start above the one before it.
    public LayoutUnit LastFloatStart { get; private set; } = LayoutUnit.Minimum;

    private ExclusionSpace(List<ExclusionArea> areas, int count)
    {
        _areas = areas;
        _count = count;
    }

    // The boxes that a layout added to its input, moved by a distance and added to another input.
    public static ExclusionSpace Merge(ExclusionSpace oldOutput, ExclusionSpace oldInput, ExclusionSpace newInput, FlowOffset distance)
    {
        var result = newInput;
        for (var i = oldInput._count; i < oldOutput._count; i++)
        {
            result = result.Add(oldOutput._areas[i].Move(distance));
        }

        return result;
    }

    public ExclusionSpace Add(ExclusionArea area)
    {
        var areas = _areas;
        if (_count == 0)
        {
            areas = [area];
        }
        else if (_count == areas.Count)
        {
            areas.Add(area);
        }
        else if (!areas[_count].Equals(area))
        {
            // Another layout already continued the list in a different way.
            areas = [.. areas.GetRange(0, _count), area];
        }

        var start = area.Rect.BlockStart;
        area.IsPastOthers = start >= _leftEnd && start >= _rightEnd;
        var result = new ExclusionSpace(areas, _count + 1)
        {
            _leftEnd = _leftEnd,
            _rightEnd = _rightEnd,
            LastFloatStart = LayoutUnit.Max(LastFloatStart, start),
            _geometry = _geometry,
        };
        _geometry = null;
        if (area.Side is FloatSide.Left)
        {
            result._leftEnd = LayoutUnit.Max(_leftEnd, area.Rect.BlockEnd);
        }
        else
        {
            result._rightEnd = LayoutUnit.Max(_rightEnd, area.Rect.BlockEnd);
        }

        result._geometry?.Add(area);
        return result;
    }

    // The end of the lowest box on some sides.
    public LayoutUnit GetClearance(FloatSides sides)
    {
        var clearance = LayoutUnit.Minimum;
        if (sides.HasFlag(FloatSides.Left))
        {
            clearance = LayoutUnit.Max(clearance, _leftEnd);
        }

        if (sides.HasFlag(FloatSides.Right))
        {
            clearance = LayoutUnit.Max(clearance, _rightEnd);
        }

        return clearance;
    }

    // Finds the first area below the offset that is wide enough. If none is, this is the first area with the full width.
    public FlowRect FindOpportunity(FlowOffset offset, LayoutUnit availableSize, bool isRightToLeft, LayoutUnit minimumSize)
    {
        return offset.Block >= GetClearance(FloatSides.Both)
            ? CreateFreeArea(offset, availableSize)
            : GetGeometry(offset.Block).FindOpportunity(offset, availableSize, isRightToLeft, minimumSize);
    }

    // All areas below the offset, from the top to the bottom. The last one has the full width and does not end.
    public List<FlowRect> FindOpportunities(FlowOffset offset, LayoutUnit availableSize, bool isRightToLeft)
    {
        return offset.Block >= GetClearance(FloatSides.Both)
            ? [CreateFreeArea(offset, availableSize)]
            : GetGeometry(offset.Block).FindOpportunities(offset, availableSize, isRightToLeft);
    }

    public bool HasSameAreas(ExclusionSpace other)
    {
        if (_count != other._count)
        {
            return false;
        }

        if (_areas == other._areas)
        {
            return true;
        }

        for (var i = 0; i < _count; i++)
        {
            if (!_areas[i].Equals(other._areas[i]))
            {
                return false;
            }
        }

        return true;
    }

    private static FlowRect CreateFreeArea(FlowOffset offset, LayoutUnit availableSize)
    {
        return new FlowRect(offset, new FlowOffset(offset.Line + availableSize.ClampNegativeToZero(), LayoutUnit.Maximum));
    }

    // The geometry for all positions below a limit. Boxes that end above it do not matter.
    private ExclusionGeometry GetGeometry(LayoutUnit limit)
    {
        if (_geometry is not null && limit >= _geometry.Limit)
        {
            return _geometry;
        }

        // The boxes are sorted by their start.
        var index = 0;
        var end = _count;
        while (index < end)
        {
            var middle = (index + end) / 2;
            if (_areas[middle].Rect.BlockStart < limit)
            {
                index = middle + 1;
            }
            else
            {
                end = middle;
            }
        }

        if (index == 0)
        {
            limit = LayoutUnit.Minimum;
        }
        else
        {
            // An earlier box can reach down to the limit, so go back to one that is below all others before it.
            index--;
            while (index > 0 && !_areas[index].IsPastOthers)
            {
                index--;
            }

            limit = _areas[index].Rect.BlockStart;
        }

        _geometry = new ExclusionGeometry(limit);
        for (var i = index; i < _count; i++)
        {
            _geometry.Add(_areas[i]);
        }

        return _geometry;
    }
}
