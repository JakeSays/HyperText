// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;

namespace HyperText.Layout.Formulas;

// Puts parts below and above another one, such as the limits of a sum or an arrow above a letter.
internal sealed class LimitLayout : FormulaLayoutAlgorithm
{
    private readonly LayoutBox _base;
    private readonly LayoutBox? _under;
    private readonly LayoutBox? _over;

    // Whether the parts are like lines below and above the base. Otherwise, they are the limits of
    // a large operator, or belong to a wide one.
    private readonly bool _hasLines;

    // The smallest distances between the boxes, and those between the baselines
    private readonly LayoutUnit _underGap;
    private readonly LayoutUnit _overGap;
    private readonly LayoutUnit _underShift;
    private readonly LayoutUnit _overShift;

    // The additional space at the outer edges
    private readonly LayoutUnit _underSpace;
    private readonly LayoutUnit _overSpace;

    private bool InheritsOperatorSize => Space.StretchedHeight is not null || Space.StretchedWidth is not null;

    public LimitLayout(LayoutFormula box, ConstraintSpace space, BoxGeometry geometry)
        : base(box, space, geometry)
    {
        _base = Parts[0];
        _under = box.FormulaKind is FormulaKind.Overscript
            ? null
            : Parts[1];
        _over = box.FormulaKind is FormulaKind.Underscript
            ? null
            : Parts[^1];
        if ((_base as LayoutFormula)?.CoreOperator is { Operator.IsLarge: true })
        {
            _underGap = Metrics.FindSize(FormulaConstant.LowerLimitGapMin, 0);
            _overGap = Metrics.FindSize(FormulaConstant.UpperLimitGapMin, 0);
            _underShift = Metrics.FindSize(FormulaConstant.LowerLimitBaselineDropMin, 0);
            _overShift = Metrics.FindSize(FormulaConstant.UpperLimitBaselineRiseMin, 0);
        }
        else if (GrowsHorizontally(_base))
        {
            _underGap = Metrics.FindSize(FormulaConstant.StretchStackGapBelowMin, 0);
            _overGap = Metrics.FindSize(FormulaConstant.StretchStackGapAboveMin, 0);
            _underShift = Metrics.FindSize(FormulaConstant.StretchStackBottomShiftDown, 0);
            _overShift = Metrics.FindSize(FormulaConstant.StretchStackTopShiftUp, 0);
        }
        else
        {
            const float GapFactor = 3;
            var thickness = Metrics.Font.UnderlineThickness;
            _hasLines = true;
            _underGap = Metrics.FindSize(FormulaConstant.UnderbarVerticalGap, GapFactor * thickness);
            _overGap = Metrics.FindSize(FormulaConstant.OverbarVerticalGap, GapFactor * thickness);
            _underSpace = Metrics.FindSize(FormulaConstant.UnderbarExtraDescender, thickness);
            _overSpace = Metrics.FindSize(FormulaConstant.OverbarExtraAscender, thickness);
        }
    }

    public override LayoutResult Layout()
    {
        AddAbsoluteBoxes();
        var width = FindWidthForOperators();
        var content = LayoutPart(_base, CreateItemSpace(_base, width));
        var ascent = LayoutUnit.Zero;
        if (_over is not null)
        {
            var over = LayoutPart(_over, CreateItemSpace(_over, width));
            ascent = _overSpace + over.Margins.BlockStart;
            Builder.AddResult(over.Result, new LogicalOffset(FindCenteredOffset(over), Edges.BlockStart + ascent));
            ascent += FindDistanceAbove(over, content) + over.Margins.BlockEnd;
        }

        ascent += content.Margins.BlockStart;
        Builder.AddResult(content.Result, new LogicalOffset(FindCenteredOffset(content), Edges.BlockStart + ascent));
        ascent = (ascent + content.Baseline).ClampNegativeToZero();
        var baseline = ascent + Edges.BlockStart;
        var descent = content.Descent;
        if (_under is not null)
        {
            var under = LayoutPart(_under, CreateItemSpace(_under, width));
            descent += under.Margins.BlockStart + FindDistanceBelow(under);
            Builder.AddResult(under.Result, new LogicalOffset(FindCenteredOffset(under), baseline + descent));
            descent += under.Size.Block + _underSpace + under.Margins.BlockEnd;
        }

        return Build(baseline, baseline + descent.ClampNegativeToZero() + Edges.BlockEnd);
    }

    protected override MinMaxSizesResult MeasureParts()
    {
        return MeasureWidestPart();
    }

    // The distance between the upper edges of the part above and of the base
    private LayoutUnit FindDistanceAbove(FormulaItem over, FormulaItem content)
    {
        if (!_hasLines)
        {
            return LayoutUnit.Max(over.Size.Block + _overGap, over.Baseline + _overShift);
        }

        if (!IsAccent("accent"))
        {
            return over.Size.Block + _overGap;
        }

        // An accent has the distance that its font has provided for a usual letter.
        var accentBaseHeight = Metrics.FindSize(FormulaConstant.AccentBaseHeight, Metrics.XHeight / 2);
        return over.Size.Block + (accentBaseHeight - content.Baseline).ClampNegativeToZero();
    }

    // The distance between the lower edge of the base and the upper edge of the part below
    private LayoutUnit FindDistanceBelow(FormulaItem under)
    {
        if (!_hasLines)
        {
            return LayoutUnit.Max(_underGap, _underShift - under.Baseline);
        }

        return IsAccent("accentunder")
            ? LayoutUnit.Zero
            : _underGap;
    }

    private bool IsAccent(string attribute)
    {
        return FormulaOperator.FindAttribute((Element)Box.Source!, attribute) is true;
    }

    // The width that horizontal operators grow to: that of the widest part
    private LayoutUnit FindWidthForOperators()
    {
        var width = LayoutUnit.Zero;
        var hasOtherParts = false;
        foreach (var part in Parts)
        {
            if (!GrowsHorizontally(part))
            {
                width = LayoutUnit.Max(width, LayoutPart(part, CreateSpace(part, true)).Size.Inline);
                hasOtherParts = true;
            }
        }

        if (hasOtherParts)
        {
            return width;
        }

        foreach (var part in Parts)
        {
            if (part != _base || !InheritsOperatorSize)
            {
                width = LayoutUnit.Max(width, LayoutPart(part, CreateSpace(part, true, null, LayoutUnit.Zero)).Size.Inline);
            }
        }

        return width;
    }

    // If something around this box defines the size of its operators, the base gets this size.
    private ConstraintSpace CreateItemSpace(LayoutBox part, LayoutUnit width)
    {
        if (part != _base || !InheritsOperatorSize)
        {
            return GrowsHorizontally(part)
                ? CreateSpace(part, false, null, width)
                : CreateSpace(part);
        }

        if (Space.StretchedHeight is { } height)
        {
            return GrowsVertically(part)
                ? CreateSpace(part, false, height)
                : CreateSpace(part);
        }

        return GrowsHorizontally(part)
            ? CreateSpace(part, false, null, Space.StretchedWidth)
            : CreateSpace(part);
    }
}
