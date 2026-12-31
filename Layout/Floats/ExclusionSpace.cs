// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Floats;

// The floating boxes of a formatting context up to some point of the layout. A space never changes:
// adding a box creates another one. The spaces share their list as long as the boxes are equal.
internal sealed class ExclusionSpace
{
    public static readonly ExclusionSpace Empty = new([], 0);

    private readonly List<ExclusionArea> _areas;
    private readonly int _count;
    private LayoutUnit _leftEnd = LayoutUnit.Minimum;
    private LayoutUnit _rightEnd = LayoutUnit.Minimum;

    // The same for large first letters, which are not floating boxes
    private LayoutUnit _leftLetterEnd = LayoutUnit.Minimum;
    private LayoutUnit _rightLetterEnd = LayoutUnit.Minimum;

    // The sides with a box that starts on the next page, and those with one that continues there
    private FloatSides _breaksBefore;
    private FloatSides _breaksInside;

    // Whether one of the boxes has a shape from the property "shape-outside".
    private bool _hasShapes;

    // Costs time to create, so it moves on to the next space.
    private ExclusionGeometry? _geometry;

    public bool IsEmpty => _count == 0;

    // Whether a floating box needs the next page.
    public bool HasBreak => _breaksBefore is not FloatSides.None || _breaksInside is not FloatSides.None;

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
        if (area.IsInitialLetter)
        {
            return AddInitialLetter(area);
        }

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
        area.IsPastOthers = start >= GetFullClearance();
        var result = CreateNext(areas);
        result.LastFloatStart = LayoutUnit.Max(LastFloatStart, start);
        result._hasShapes |= area.Shape is not null;
        result._geometry = _geometry?.KeepsShapes == result._hasShapes
            ? _geometry
            : null;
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

    // Adds a box that starts on the next page. The area ends at the end of this page.
    public ExclusionSpace AddBreakBefore(ExclusionArea area)
    {
        var result = Add(area);
        result._breaksBefore |= GetSides(area.Side);
        return result;
    }

    // Adds a box that continues on the next page.
    public ExclusionSpace AddBreakInside(ExclusionArea area)
    {
        var result = Add(area);
        result._breaksInside |= GetSides(area.Side);
        return result;
    }

    // Whether content with the property "clear" can only be on the next page, because a floating
    // box continues there.
    public bool NeedsClearancePastPage(FloatSides sides)
    {
        return ((_breaksBefore | _breaksInside) & sides) is not FloatSides.None;
    }

    // Whether the next floating box also has to start on the next page.
    public bool NeedsBreakBeforeFloat(FloatSides clearSides)
    {
        return _breaksBefore is not FloatSides.None || NeedsClearancePastPage(clearSides);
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

    // The end of the lowest first letter with the property "initial-letter" on some sides
    public LayoutUnit GetInitialLetterClearance(FloatSides sides)
    {
        var clearance = LayoutUnit.Minimum;
        if (sides.HasFlag(FloatSides.Left))
        {
            clearance = LayoutUnit.Max(clearance, _leftLetterEnd);
        }

        if (sides.HasFlag(FloatSides.Right))
        {
            clearance = LayoutUnit.Max(clearance, _rightLetterEnd);
        }

        return clearance;
    }

    // The end of the lowest box or first letter on both sides. Everything below has the full width.
    public LayoutUnit GetFullClearance()
    {
        return LayoutUnit.Max(GetClearance(FloatSides.Both), GetInitialLetterClearance(FloatSides.Both));
    }

    // Finds the first area below the offset that is wide enough. If none is, this is the first area
    // with the full width.
    public FreeArea FindOpportunity(FlowOffset offset, LayoutUnit availableSize, bool isRightToLeft, LayoutUnit minimumSize)
    {
        return offset.Block >= GetFullClearance()
            ? CreateFreeArea(offset, availableSize)
            : GetGeometry(offset.Block).FindOpportunity(offset, availableSize, isRightToLeft, minimumSize);
    }

    // All areas below the offset, from the top to the bottom. The last one has the full width and
    // does not end.
    public List<FreeArea> FindOpportunities(FlowOffset offset, LayoutUnit availableSize, bool isRightToLeft)
    {
        return offset.Block >= GetFullClearance()
            ? [CreateFreeArea(offset, availableSize)]
            : GetGeometry(offset.Block).FindOpportunities(offset, availableSize, isRightToLeft);
    }

    public bool HasSameAreas(ExclusionSpace other)
    {
        if (_count != other._count || _breaksBefore != other._breaksBefore || _breaksInside != other._breaksInside)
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

    private static FloatSides GetSides(FloatSide side)
    {
        return side is FloatSide.Left
            ? FloatSides.Left
            : FloatSides.Right;
    }

    private static FreeArea CreateFreeArea(FlowOffset offset, LayoutUnit availableSize)
    {
        return new FreeArea(new FlowRect(offset, new FlowOffset(offset.Line + availableSize.ClampNegativeToZero(), LayoutUnit.Maximum)));
    }

    // The letter can be above floating boxes that already have a place, but the areas are sorted by
    // their start. So, this always needs a new list.
    private ExclusionSpace AddInitialLetter(ExclusionArea area)
    {
        var start = area.Rect.BlockStart;
        area.IsPastOthers = start >= GetFullClearance();
        var areas = _areas.GetRange(0, _count);
        var index = areas.FindIndex(other => start < other.Rect.BlockStart);
        if (index < 0)
        {
            index = _count;
        }

        areas.Insert(index, area);
        var result = CreateNext(areas);
        if (area.Side is FloatSide.Left)
        {
            result._leftLetterEnd = LayoutUnit.Max(_leftLetterEnd, area.Rect.BlockEnd);
        }
        else
        {
            result._rightLetterEnd = LayoutUnit.Max(_rightLetterEnd, area.Rect.BlockEnd);
        }

        return result;
    }

    // The same space with one more area
    private ExclusionSpace CreateNext(List<ExclusionArea> areas)
    {
        return new ExclusionSpace(areas, _count + 1)
        {
            _leftEnd = _leftEnd,
            _rightEnd = _rightEnd,
            _leftLetterEnd = _leftLetterEnd,
            _rightLetterEnd = _rightLetterEnd,
            LastFloatStart = LastFloatStart,
            _breaksBefore = _breaksBefore,
            _breaksInside = _breaksInside,
            _hasShapes = _hasShapes,
        };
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
            // An earlier box can extend down to the limit, so go back to one that is below all
            // others before it.
            index--;
            while (index > 0 && !_areas[index].IsPastOthers)
            {
                index--;
            }

            limit = _areas[index].Rect.BlockStart;
        }

        _geometry = new ExclusionGeometry(limit, _hasShapes);
        for (var i = index; i < _count; i++)
        {
            _geometry.Add(_areas[i]);
        }

        return _geometry;
    }
}
