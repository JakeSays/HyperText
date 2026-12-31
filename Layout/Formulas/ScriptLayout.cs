// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Layout.Text;

namespace HyperText.Layout.Formulas;

// Puts indices and exponents beside a part of a formula. Some elements also have pairs of them
// before the base.
internal sealed class ScriptLayout : FormulaLayoutAlgorithm
{
    private readonly LayoutBox _base;
    private readonly List<LayoutBox> _subscripts = [];
    private readonly List<LayoutBox> _superscripts = [];

    // The empty element between the pairs after the base and those before it, or null
    private readonly LayoutBox? _separator;

    // The number of scripts after the base. All others are before it.
    private readonly int _trailingCount;

    private LayoutUnit SpaceAfterScript
    {
        get
        {
            const int FontSizePart = 5;
            return Metrics.FindSize(FormulaConstant.SpaceAfterScript, Metrics.FontSize / FontSizePart);
        }
    }

    public ScriptLayout(LayoutFormula box, ConstraintSpace space, BoxGeometry geometry)
        : base(box, space, geometry)
    {
        _base = Parts[0];
        for (var i = 1; i < Parts.Count; i++)
        {
            var part = Parts[i];
            if (part is LayoutFormula { IsScriptSeparator: true } && box.FormulaKind is FormulaKind.Multiscripts)
            {
                _separator = part;
                _trailingCount = _subscripts.Count;
            }
            else if (IsNextSuperscript())
            {
                _superscripts.Add(part);
            }
            else
            {
                _subscripts.Add(part);
            }
        }

        if (_separator is null)
        {
            _trailingCount = int.Max(_subscripts.Count, _superscripts.Count);
        }
    }

    public override LayoutResult Layout()
    {
        AddAbsoluteBoxes();
        var separator = _separator is null
            ? null
            : LayoutPart(_separator);
        var subscripts = _subscripts.ConvertAll(LayoutPart);
        var superscripts = _superscripts.ConvertAll(LayoutPart);
        var content = LayoutPart(_base);
        var scriptMetrics = FindScriptMetrics(content, subscripts, superscripts, out var subscriptShift, out var superscriptShift);
        var ascent = LayoutUnit.Max(content.Ascent, scriptMetrics.Ascent + superscriptShift).ClampNegativeToZero();
        var descent = LayoutUnit.Max(content.Descent, scriptMetrics.Descent + subscriptShift).ClampNegativeToZero();
        var baseline = ascent + Edges.BlockStart;
        var offset = Edges.InlineStart;
        var space = SpaceAfterScript;
        for (var i = _trailingCount; i < subscripts.Count; i++)
        {
            offset += space + LayoutUnit.Max(subscripts[i].Size.Inline, superscripts[i].Size.Inline);
            AddItem(subscripts[i], offset - subscripts[i].Size.Inline + subscripts[i].Margins.InlineStart, baseline + subscriptShift);
            AddItem(superscripts[i], offset - superscripts[i].Size.Inline + superscripts[i].Margins.InlineStart, baseline - superscriptShift);
        }

        offset += content.Margins.InlineStart;
        AddItem(content, offset, baseline);
        if (separator is not null)
        {
            AddItem(separator, offset, baseline);
        }

        // An index is closer to a large operator that leans to the right, such as an integral.
        var italicCorrection = LayoutUnit.Min(content.Size.Inline, content.ItalicCorrection);
        offset += content.Size.Inline + content.Margins.InlineEnd;
        for (var i = 0; i < _trailingCount; i++)
        {
            var width = LayoutUnit.Zero;
            if (i < subscripts.Count)
            {
                var subscriptOffset = (offset + subscripts[i].Margins.InlineStart - italicCorrection).ClampNegativeToZero();
                AddItem(subscripts[i], subscriptOffset, baseline + subscriptShift);
                width = subscripts[i].Size.Inline;
            }

            if (i < superscripts.Count)
            {
                AddItem(superscripts[i], offset + superscripts[i].Margins.InlineStart, baseline - superscriptShift);
                width = LayoutUnit.Max(width, superscripts[i].Size.Inline);
            }

            offset += space + width;
        }

        return Build(baseline, ascent + descent + Edges.BlockSum);
    }

    protected override MinMaxSizesResult MeasureParts()
    {
        var content = MeasurePart(_base);
        var sizes = content.Sizes;
        var dependsOnBlockConstraints = content.DependsOnBlockConstraints;

        // As in Chrome, a pair is at least as wide as each of the pairs before it.
        var pairSizes = default(MinMaxSizes);
        for (var i = 0; i < int.Max(_subscripts.Count, _superscripts.Count); i++)
        {
            Include(_subscripts, i);
            Include(_superscripts, i);
            AddSizes(ref sizes, pairSizes);
            sizes.Add(SpaceAfterScript);
        }

        sizes.Add(Edges.InlineSum);
        return new MinMaxSizesResult(sizes, dependsOnBlockConstraints);

        void Include(List<LayoutBox> scripts, int index)
        {
            if (index >= scripts.Count)
            {
                return;
            }

            var result = MeasurePart(scripts[index]);
            pairSizes.Encompass(result.Sizes);
            dependsOnBlockConstraints |= result.DependsOnBlockConstraints;
        }
    }

    // The offsets are those of the left edge inside of the margin and of the baseline.
    private void AddItem(FormulaItem item, LayoutUnit offset, LayoutUnit baseline)
    {
        Builder.AddResult(item.Result, new LogicalOffset(offset, baseline - item.Baseline));
    }

    private bool IsNextSuperscript()
    {
        return Box.FormulaKind is FormulaKind.Superscript or FormulaKind.Overscript || _subscripts.Count > _superscripts.Count;
    }

    // Finds the baselines of the scripts, which all pairs share, relative to that of the base. The
    // result is the largest size above and below them.
    private LineMetrics FindScriptMetrics(
        FormulaItem content,
        List<FormulaItem> subscripts,
        List<FormulaItem> superscripts,
        out LayoutUnit subscriptShift,
        out LayoutUnit superscriptShift)
    {
        const float SubscriptShiftPart = 3;
        const int GapPart = 5;
        const float BottomPart = 4;
        const float LimitFactor = 4;
        const float LimitPart = 5;
        var height = Metrics.XHeight;

        // As in Chrome, the property "math-shift" does not have an effect on two limits beside a
        // sum.
        var isCompact = Style.User.MathShift is CssValueKeyword.Compact && Box.FormulaKind is not FormulaKind.UnderscriptAndOverscript;
        var superscriptConstant = isCompact
            ? FormulaConstant.SuperscriptShiftUpCramped
            : FormulaConstant.SuperscriptShiftUp;
        var minimumSubscriptShift = LayoutUnit.Max(
            Metrics.FindSize(FormulaConstant.SubscriptShiftDown, height / SubscriptShiftPart),
            content.Descent + Metrics.FindSize(FormulaConstant.SubscriptBaselineDropMin, height / 2));
        var minimumSuperscriptShift = LayoutUnit.Max(
            Metrics.FindSize(superscriptConstant, height),
            content.Ascent - Metrics.FindSize(FormulaConstant.SuperscriptBaselineDropMax, height / 2));
        var maximumSubscriptTop = Metrics.FindSize(FormulaConstant.SubscriptTopMax, LimitFactor * height / LimitPart);
        var minimumSuperscriptBottom = Metrics.FindSize(FormulaConstant.SuperscriptBottomMin, height / BottomPart);
        var minimumGap = Metrics.FindSize(FormulaConstant.SubSuperscriptGapMin, Metrics.FontSize / GapPart);
        var movedSuperscriptBottom = Metrics.FindSize(FormulaConstant.SuperscriptBottomMaxWithSubscript, LimitFactor * height / LimitPart);
        var metrics = default(LineMetrics);
        if (subscripts.Count + superscripts.Count == 1)
        {
            // The size of a single script can be negative, for example that of a star, which is
            // above the baseline.
            metrics = new LineMetrics(LayoutUnit.Minimum, LayoutUnit.Minimum);
        }

        var hasPairs = Box.FormulaKind is FormulaKind.Multiscripts;
        subscriptShift = hasPairs
            ? minimumSubscriptShift
            : LayoutUnit.Zero;
        superscriptShift = hasPairs
            ? minimumSuperscriptShift
            : LayoutUnit.Zero;
        for (var i = 0; i < int.Max(subscripts.Count, superscripts.Count); i++)
        {
            var subscript = i < subscripts.Count
                ? subscripts[i]
                : null;
            var superscript = i < superscripts.Count
                ? superscripts[i]
                : null;
            var ownSubscriptShift = LayoutUnit.Zero;
            var ownSuperscriptShift = LayoutUnit.Zero;
            if (subscript is not null)
            {
                metrics.Descent = LayoutUnit.Max(metrics.Descent, subscript.Descent);
                ownSubscriptShift = LayoutUnit.Max(minimumSubscriptShift, subscript.Ascent - maximumSubscriptTop);
            }

            if (superscript is not null)
            {
                metrics.Ascent = LayoutUnit.Max(metrics.Ascent, superscript.Ascent);
                ownSuperscriptShift = LayoutUnit.Max(minimumSuperscriptShift, minimumSuperscriptBottom + superscript.Descent);
            }

            if (subscript is not null && superscript is not null)
            {
                var superscriptBottom = ownSuperscriptShift - superscript.Descent;
                var missingGap = minimumGap - (ownSubscriptShift - subscript.Ascent + superscriptBottom);
                if (missingGap > LayoutUnit.Zero)
                {
                    // The upper script moves first, but only up to a certain height.
                    var distance = LayoutUnit.Min(movedSuperscriptBottom - superscriptBottom, missingGap).ClampNegativeToZero();
                    ownSuperscriptShift += distance;
                    ownSubscriptShift += missingGap - distance;
                }
            }

            subscriptShift = LayoutUnit.Max(subscriptShift, ownSubscriptShift);
            superscriptShift = LayoutUnit.Max(superscriptShift, ownSuperscriptShift);
        }

        return metrics;
    }
}
