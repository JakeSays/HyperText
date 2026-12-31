// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Layout.Text;
using HyperText.Style.Formulas;

namespace HyperText.Layout.Formulas;

// An operator with a larger form: a parenthesis that is as high as its neighbors, or the large sign
// of a sum.
internal sealed class OperatorLayout : FormulaLayoutAlgorithm
{
    private readonly FormulaOperator _operator;

    public OperatorLayout(LayoutFormula box, ConstraintSpace space, BoxGeometry geometry)
        : base(box, space, geometry)
    {
        _operator = box.Operator;
    }

    public override LayoutResult Layout()
    {
        // The usual text is in the box as well, for example for the selection, but the painter only
        // draws the larger form.
        if (LayoutSingleLine() is { } line)
        {
            Builder.AddResult(line, default);
        }

        var target = default(LineMetrics);
        LayoutUnit size;
        if (!_operator.IsStretchy)
        {
            size = Metrics.FindSize(FormulaConstant.DisplayOperatorMinHeight, 0);
        }
        else if (!_operator.IsVertical)
        {
            size = Space.StretchedWidth ?? LayoutUnit.Zero;
        }
        else
        {
            target = FindTarget();
            size = target.Height;
        }

        var symbol = Metrics.Font.Stretch(_operator.Character, _operator.IsVertical, Direction.IsRightToLeft, size.ToSingle());
        var symbolMetrics = new LineMetrics(LayoutUnit.Floor(symbol.Ascent), LayoutUnit.Floor(symbol.Descent));
        var distance = FindDistance(symbolMetrics, target);
        var baseline = Edges.BlockStart + symbolMetrics.Ascent - distance;
        SetSize(baseline, baseline + symbolMetrics.Descent + Edges.BlockEnd + distance);
        Builder.Formula = new FormulaParts
        {
            Symbol = symbol.Text,
            SymbolOrigin = FindOrigin(LayoutUnit.FromPixels(symbol.Width), symbolMetrics),
            ReplacesText = true,
            ItalicCorrection = LayoutUnit.FromPixels(symbol.ItalicCorrection),
        };
        return Build();
    }

    // An operator has its width even with "contain: size", as in Chrome.
    protected override MinMaxSizesResult? FindIndependentSizes()
    {
        return null;
    }

    protected override MinMaxSizesResult MeasureParts()
    {
        var font = Metrics.Font;
        var isRightToLeft = Direction.IsRightToLeft;
        var sizes = default(MinMaxSizes);
        if (_operator is { IsStretchy: true, IsVertical: true })
        {
            sizes = font.MeasureWidths(_operator.Character, isRightToLeft);
        }
        else if (_operator.IsStretchy)
        {
            // The other parts decide about the width of the operator, so only its usual form counts
            // here.
            sizes.Encompass(LayoutUnit.FromPixels(font.Stretch(_operator.Character, false, isRightToLeft, 0).Width));
        }
        else
        {
            var height = Metrics.FindSize(FormulaConstant.DisplayOperatorMinHeight, 0).ToSingle();
            sizes.Encompass(LayoutUnit.FromPixels(font.Stretch(_operator.Character, true, isRightToLeft, height).Width));
        }

        sizes.Add(Edges.InlineSum);
        return new MinMaxSizesResult(sizes);
    }

    // How far the operator should be above and below the baseline, within the limits from its
    // attributes
    private LineMetrics FindTarget()
    {
        if (Space.StretchedHeight is not { } target)
        {
            return default;
        }

        var axis = Metrics.AxisHeight;
        if (_operator.IsSymmetric)
        {
            var half = LayoutUnit.Max(target.Ascent - axis, target.Descent + axis);
            target = new LineMetrics(half + axis, half - axis);
        }

        var usualHeight = LayoutUnit.FromPixels(Metrics.Font.MeasureHeight(_operator.Character));
        var minimum = (Metrics.FindSize(FormulaAttribute.MinimumSize, usualHeight) ?? usualHeight).ClampNegativeToZero();
        var maximum = LayoutUnit.Max(Metrics.FindSize(FormulaAttribute.MaximumSize, usualHeight) ?? LayoutUnit.Maximum, minimum);
        if (target.Height <= LayoutUnit.Zero)
        {
            var ascent = (minimum / 2) + axis;
            return new LineMetrics(ascent, minimum - ascent);
        }

        if (target.Height < minimum)
        {
            return ScaleTo(minimum);
        }

        return maximum < target.Height
            ? ScaleTo(maximum)
            : target;

        LineMetrics ScaleTo(LayoutUnit height)
        {
            var ascent = (target.Ascent - axis).ClampNegativeToZero().Scale(height, target.Height) + axis;
            return new LineMetrics(ascent, height - ascent);
        }
    }

    // How far the operator has to move down, so that its middle is at the same height as that of
    // its neighbors
    private LayoutUnit FindDistance(LineMetrics symbol, LineMetrics target)
    {
        if (_operator is { IsStretchy: true, IsVertical: true })
        {
            return (symbol.Ascent - symbol.Descent - (target.Ascent - target.Descent)) / 2;
        }

        return _operator is { IsLarge: true, IsSymmetric: true }
            ? (symbol.Ascent - symbol.Descent - (Metrics.AxisHeight * 2)) / 2
            : LayoutUnit.Zero;
    }

    // The box can be wider than the symbol, because its width comes from all forms of the operator.
    // The symbol is in the middle then.
    private PhysicalOffset FindOrigin(LayoutUnit width, LineMetrics symbol)
    {
        var edges = Direction.ToPhysical(Builder.BorderPadding);
        var outerSize = Direction.ToPhysical(Builder.Size);
        var offset = Direction.ToPhysical(new LogicalOffset(LayoutUnit.Zero, symbol.Ascent), outerSize, new PhysicalSize(width, symbol.Height));
        var freeSpace = (outerSize.Width - edges.Left - edges.Right - width) / 2;
        var distance = Direction.IsRightToLeft
            ? -freeSpace
            : freeSpace;
        return offset + new PhysicalOffset(edges.Left + distance, edges.Top);
    }
}
