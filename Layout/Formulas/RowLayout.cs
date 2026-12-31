// Copyright 2019 The Chromium Authors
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
using HyperText.Style.Formulas;

namespace HyperText.Layout.Formulas;

// Puts the parts of a formula beside each other on the same baseline, with space around the
// operators.
internal sealed class RowLayout : FormulaLayoutAlgorithm
{
    // Whether the operators get their space here. If the whole row counts as an operator, the row
    // around it adds the space.
    private readonly bool _addsSpace;

    public RowLayout(LayoutFormula box, ConstraintSpace space, BoxGeometry geometry)
        : base(box, space, geometry)
    {
        _addsSpace = box.IsRoot || box.CoreOperator is null;
    }

    public override LayoutResult Layout()
    {
        AddAbsoluteBoxes();
        var items = new List<FormulaItem>(Parts.Count);
        var offsets = new List<LayoutUnit>(Parts.Count);
        var width = LayoutUnit.Zero;
        var offset = LayoutUnit.Zero;
        var baseline = LayoutUnit.Zero;
        var ascent = LayoutUnit.Zero;
        var descent = LayoutUnit.Zero;
        var ownHeight = FindHeightForOperators();
        foreach (var part in Parts)
        {
            var item = LayoutPart(part, CreateItemSpace(part, ownHeight));
            offset += item.Margins.InlineStart + FindSpace(part, FormulaAttribute.LeadingSpace);
            items.Add(item);
            offsets.Add(offset);
            offset += item.Size.Inline + item.Margins.InlineEnd + FindSpace(part, FormulaAttribute.TrailingSpace);
            width = LayoutUnit.Max(width, offset);
            baseline = LayoutUnit.Max(baseline, item.Ascent);

            // As in Chrome, the margin above a part counts twice for the upper half of the row, and
            // the lower half lacks it.
            ascent = LayoutUnit.Max(ascent, item.Ascent + item.Margins.BlockStart);
            descent = LayoutUnit.Max(descent, item.Descent - item.Margins.BlockStart);
        }

        // A formula with a paragraph of its own is in the middle.
        var start = Edges.InlineStart;
        if (Box.IsRoot && Style.Box.Display is { Outside: CssValueKeyword.Block, Inside: CssValueKeyword.Math })
        {
            start += ((Builder.InitialSize.Inline - width) / 2).ClampNegativeToZero();
        }

        baseline += Edges.BlockStart;
        for (var i = 0; i < items.Count; i++)
        {
            Builder.AddResult(items[i].Result, new LogicalOffset(start + offsets[i], baseline - items[i].Baseline));
        }

        return Build(baseline, ascent + descent + Edges.BlockSum);
    }

    protected override MinMaxSizesResult MeasureParts()
    {
        var sizes = default(MinMaxSizes);
        var dependsOnBlockConstraints = false;
        foreach (var part in Parts)
        {
            var result = MeasurePart(part);
            AddSizes(ref sizes, result.Sizes);
            sizes.Add(FindSpace(part, FormulaAttribute.LeadingSpace) + FindSpace(part, FormulaAttribute.TrailingSpace));
            dependsOnBlockConstraints |= result.DependsOnBlockConstraints;
        }

        // Negative margins can be larger than the content.
        sizes.Encompass(LayoutUnit.Zero);
        sizes.Add(Edges.InlineSum);
        return new MinMaxSizesResult(sizes, dependsOnBlockConstraints);
    }

    // The space at one side of a part, which is only there for operators
    private LayoutUnit FindSpace(LayoutBox part, FormulaAttribute side)
    {
        if (!_addsSpace || part is not LayoutFormula { CoreOperator: { } coreOperator })
        {
            return LayoutUnit.Zero;
        }

        var properties = coreOperator.Operator;
        var usualSpace = side is FormulaAttribute.LeadingSpace
            ? properties.LeadingSpace
            : properties.TrailingSpace;
        var metrics = new FormulaMetrics(coreOperator.Style, Box.Tree.Fonts);
        var usualSize = LayoutUnit.FromPixels(usualSpace * metrics.FontSize);
        var size = metrics.FindSize(side, usualSize) ?? usualSize;
        return size.ClampNegativeToZero();
    }

    // The height that vertical operators in the row grow to, or null if something around the row
    // defines the size of its operators.
    private LineMetrics? FindHeightForOperators()
    {
        if (Space.StretchedHeight is not null || Space.StretchedWidth is not null)
        {
            return null;
        }

        var height = default(LineMetrics);
        var hasOtherParts = false;
        foreach (var part in Parts)
        {
            if (!GrowsVertically(part))
            {
                Include(LayoutPart(part, CreateSpace(part, true)));
                hasOtherParts = true;
            }
        }

        if (!hasOtherParts)
        {
            foreach (var part in Parts)
            {
                Include(LayoutPart(part, CreateSpace(part, true, default(LineMetrics))));
            }
        }

        return height;

        void Include(FormulaItem item)
        {
            height.Unite(new LineMetrics(item.Baseline, item.Size.Block - item.Baseline));
        }
    }

    private ConstraintSpace CreateItemSpace(LayoutBox part, LineMetrics? ownHeight)
    {
        if ((ownHeight ?? Space.StretchedHeight) is { } height)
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
