// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;

namespace HyperText.Layout.Formulas;

// Puts two parts above each other, usually with a line between them.
internal sealed class FractionLayout : FormulaLayoutAlgorithm
{
    public FractionLayout(LayoutFormula box, ConstraintSpace space, BoxGeometry geometry)
        : base(box, space, geometry)
    {
    }

    public override LayoutResult Layout()
    {
        AddAbsoluteBoxes();
        var numerator = LayoutPart(Parts[0]);
        var denominator = LayoutPart(Parts[1]);
        var thickness = Metrics.FractionLineThickness;

        // How far the baselines of the parts are from that of the fraction
        LayoutUnit numeratorShift;
        LayoutUnit denominatorShift;
        if (thickness.IsZero)
        {
            FindShiftsWithoutLine(numerator, denominator, out numeratorShift, out denominatorShift);
        }
        else
        {
            FindShifts(numerator, denominator, thickness, out numeratorShift, out denominatorShift);
        }

        var ascent = LayoutUnit.Max(numeratorShift + numerator.Ascent, denominator.Ascent - denominatorShift).ClampNegativeToZero();
        var descent = LayoutUnit.Max(numerator.Descent - numeratorShift, denominatorShift + denominator.Descent).ClampNegativeToZero();
        var baseline = ascent + Edges.BlockStart;
        Builder.AddResult(numerator.Result, new LogicalOffset(FindCenteredOffset(numerator), baseline - numeratorShift - numerator.Baseline));
        Builder.AddResult(denominator.Result, new LogicalOffset(FindCenteredOffset(denominator), baseline + denominatorShift - denominator.Baseline));
        SetSize(baseline, ascent + descent + Edges.BlockSum);
        if (!thickness.IsZero)
        {
            var padding = Direction.ToPhysical(Builder.BorderPadding);
            var width = Builder.Size.Inline - Builder.BorderPadding.InlineSum;
            var offset = new PhysicalOffset(padding.Left, baseline - Metrics.AxisHeight);
            Builder.Formula = new FormulaParts { Bar = new PhysicalRect(offset, new PhysicalSize(width, thickness)) };
        }

        return Build();
    }

    protected override MinMaxSizesResult MeasureParts()
    {
        return MeasureWidestPart();
    }

    private void FindShifts(
        FormulaItem numerator,
        FormulaItem denominator,
        LayoutUnit thickness,
        out LayoutUnit numeratorShift,
        out LayoutUnit denominatorShift)
    {
        const float DisplayGapFactor = 3;
        var ruleThickness = Metrics.Font.UnderlineThickness;
        var defaultGap = Metrics.HasDisplayStyle
            ? DisplayGapFactor * ruleThickness
            : ruleThickness;
        var numeratorGap = Metrics.FindSize(FormulaConstant.FractionNumeratorGapMin, FormulaConstant.FractionNumDisplayStyleGapMin, defaultGap);
        var denominatorGap = Metrics.FindSize(
            FormulaConstant.FractionDenominatorGapMin,
            FormulaConstant.FractionDenomDisplayStyleGapMin,
            numeratorGap.ToSingle());
        var minimumNumeratorShift = Metrics.FindSize(
            FormulaConstant.FractionNumeratorShiftUp,
            FormulaConstant.FractionNumeratorDisplayStyleShiftUp,
            0);
        var minimumDenominatorShift = Metrics.FindSize(
            FormulaConstant.FractionDenominatorShiftDown,
            FormulaConstant.FractionDenominatorDisplayStyleShiftDown,
            0);
        var axisHeight = Metrics.AxisHeight;
        numeratorShift = LayoutUnit.Max(minimumNumeratorShift, axisHeight + (thickness / 2) + numeratorGap + numerator.Descent);
        denominatorShift = LayoutUnit.Max(minimumDenominatorShift, (thickness / 2) + denominatorGap + denominator.Ascent - axisHeight);
    }

    // If the line has a thickness of zero, only the parts have a certain distance from each other.
    private void FindShiftsWithoutLine(FormulaItem numerator, FormulaItem denominator, out LayoutUnit numeratorShift, out LayoutUnit denominatorShift)
    {
        const float DisplayGapFactor = 7;
        const float GapFactor = 3;
        var gapFactor = Metrics.HasDisplayStyle
            ? DisplayGapFactor
            : GapFactor;
        var minimumGap = Metrics.FindSize(
            FormulaConstant.StackGapMin,
            FormulaConstant.StackDisplayStyleGapMin,
            gapFactor * Metrics.Font.UnderlineThickness);
        numeratorShift = Metrics.FindSize(FormulaConstant.StackTopShiftUp, FormulaConstant.StackTopDisplayStyleShiftUp, 0);
        denominatorShift = Metrics.FindSize(FormulaConstant.StackBottomShiftDown, FormulaConstant.StackBottomDisplayStyleShiftDown, 0);
        var gap = denominatorShift - denominator.Ascent + numeratorShift - numerator.Descent;
        if (gap < minimumGap)
        {
            var missingGap = minimumGap - gap;
            numeratorShift += missingGap / 2;
            denominatorShift += missingGap - (missingGap / 2);
        }
    }
}
