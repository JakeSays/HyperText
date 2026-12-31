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

// An empty area. Its width and its height are properties of the style, and only its baseline is
// special.
internal sealed class SpaceLayout : FormulaLayoutAlgorithm
{
    public SpaceLayout(LayoutFormula box, ConstraintSpace space, BoxGeometry geometry)
        : base(box, space, geometry)
    {
    }

    public override LayoutResult Layout()
    {
        var ascent = Metrics.FindSize(FormulaAttribute.Height, LayoutUnit.Zero) ?? LayoutUnit.Zero;
        return Build(Edges.BlockStart + ascent, Edges.BlockSum);
    }

    protected override MinMaxSizesResult MeasureParts()
    {
        return new MinMaxSizesResult(new MinMaxSizes(Edges.InlineSum));
    }
}
