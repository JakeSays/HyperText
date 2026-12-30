// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Style.Formulas;

namespace HyperText.Layout.Formulas;

// Changes the size of a part and its place in it.
internal sealed class PaddedLayout : FormulaLayoutAlgorithm
{
    public PaddedLayout(LayoutFormula box, ConstraintSpace space, BoxGeometry geometry)
        : base(box, space, geometry)
    {
    }

    public override LayoutResult Layout()
    {
        AddAbsoluteBoxes();
        var content = Parts.Count == 0
            ? null
            : LayoutPart(Parts[0]);
        var ascent = FindSize(FormulaAttribute.Height) ?? content?.Ascent ?? LayoutUnit.Zero;
        var descent = FindSize(FormulaAttribute.Depth) ?? content?.Descent ?? LayoutUnit.Zero;
        var baseline = Edges.BlockStart + ascent;
        if (content is not null)
        {
            var leadingSpace = FindSize(FormulaAttribute.LeadingSpace) ?? LayoutUnit.Zero;
            var verticalOffset = Metrics.FindSize(FormulaAttribute.VerticalOffset, LayoutUnit.Zero) ?? LayoutUnit.Zero;
            Builder.AddResult(content.Result, new LogicalOffset(Edges.InlineStart + leadingSpace, baseline - content.Ascent - verticalOffset));
        }

        return Build(baseline, baseline + descent + Edges.BlockEnd);
    }

    protected override MinMaxSizesResult MeasureParts()
    {
        return MeasureWidestPart();
    }

    private LayoutUnit? FindSize(FormulaAttribute attribute)
    {
        return Metrics.FindSize(attribute, LayoutUnit.Zero)?.ClampNegativeToZero();
    }
}
