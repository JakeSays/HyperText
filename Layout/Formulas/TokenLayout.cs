// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Blocks;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;

namespace HyperText.Layout.Formulas;

// A text in a formula. It is only as high as its visible part, so that the parts of a fraction are
// close to the line between them.
internal sealed class TokenLayout : FormulaLayoutAlgorithm
{
    private readonly BoxGeometry _geometry;

    public TokenLayout(LayoutFormula box, ConstraintSpace space, BoxGeometry geometry)
        : base(box, space, geometry)
    {
        _geometry = geometry;
    }

    public override LayoutResult Layout()
    {
        // Chrome only displays the first line of a long text. The standard demands usual lines
        // then.
        if (LayoutSingleLine() is not { Fragment: LineFragment line } result)
        {
            return BlockLayoutAlgorithm.Layout(Box, Space, _geometry, default);
        }

        var ink = Metrics.Font.MeasureText(Box.ElementText!, Direction.IsRightToLeft);
        var baseline = Edges.BlockStart + ink.Ascent;
        Builder.AddResult(result, new LogicalOffset(Edges.InlineStart, baseline - line.Metrics.Ascent));
        return Build(baseline, baseline + ink.Descent + Edges.BlockEnd);
    }

    protected override MinMaxSizesResult MeasureParts()
    {
        return new BlockLayoutAlgorithm(Box, Space, _geometry).ComputeMinMaxSizes(LayoutUnit.Zero, LayoutUnit.Zero);
    }
}
