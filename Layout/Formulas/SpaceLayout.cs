// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using Std.Html.Layout.Boxes;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Sizing;
using Std.Html.Style.Formulas;

namespace Std.Html.Layout.Formulas;

// An empty area. Its width and its height are properties of the style, and only its baseline is special.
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
