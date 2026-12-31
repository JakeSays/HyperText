// Copyright 2019 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Css.Properties;
using HyperText.Layout.Absolute;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Sizing;
using HyperText.Layout.Text;
using HyperText.Style;

namespace HyperText.Layout.Formulas;

// The common steps for all arrangements in a formula. The rules are those of the standard "MathML
// Core". A formula always stays on one page.
internal abstract class FormulaLayoutAlgorithm
{
    private readonly BoxStrut _borderPadding;

    protected LayoutFormula Box { get; }

    protected ComputedStyle Style { get; }

    protected ConstraintSpace Space { get; }

    protected BoxFragmentBuilder Builder { get; }

    // The border and the padding together with the room for scroll bars
    protected BoxStrut Edges { get; }

    protected LogicalSize AvailableSize { get; }

    protected FormulaMetrics Metrics { get; }

    protected CssWritingDirection Direction => Space.Direction;

    protected List<LayoutBox> Parts => Box.Parts;

    protected FormulaLayoutAlgorithm(LayoutFormula box, ConstraintSpace space, BoxGeometry geometry)
    {
        Box = box;
        Style = box.Style;
        Space = space;
        Builder = new BoxFragmentBuilder(box, space, geometry);
        Edges = geometry.Edges;
        _borderPadding = geometry.BorderPadding;
        AvailableSize = BoxSizes.ComputeChildAvailableSize(space, box, geometry);
        Metrics = new FormulaMetrics(box.Style, box.Tree.Fonts);
    }

    public abstract LayoutResult Layout();

    public MinMaxSizesResult ComputeMinMaxSizes()
    {
        return FindIndependentSizes() ?? MeasureParts();
    }

    // The widths if they do not depend on the content
    protected virtual MinMaxSizesResult? FindIndependentSizes()
    {
        return BoxSizes.FindContentIndependentSizes(Box, Edges);
    }

    protected abstract MinMaxSizesResult MeasureParts();

    // The space for a part. An operator that grows gets the size of its neighbors.
    protected ConstraintSpace CreateSpace(
        LayoutBox part,
        bool isMeasuring = false,
        LineMetrics? stretchedHeight = null,
        LayoutUnit? stretchedWidth = null)
    {
        var builder = new ConstraintSpaceBuilder(Style, part.Style, Box.Tree, true, isMeasuring)
        {
            IsContainerMeasuring = Space.IsMeasuring,
            AvailableSize = AvailableSize,
            SharesAnnotationSpace = Space.SharesAnnotationSpace,
        };
        var space = builder.Build();
        space.StretchedHeight = stretchedHeight;
        space.StretchedWidth = stretchedWidth;
        return space;
    }

    protected FormulaItem LayoutPart(LayoutBox part)
    {
        return LayoutPart(part, CreateSpace(part));
    }

    protected FormulaItem LayoutPart(LayoutBox part, ConstraintSpace space)
    {
        var result = part.Layout(space);
        var margins = BoxEdges.ComputeMargins(space, part.Style, Direction);
        var baseline = Baselines.GetBaseline(result.Box, Direction, Style, false);
        return new FormulaItem(part, result, margins, result.Box.GetSize(Direction), baseline);
    }

    // The smallest and the largest width of a part with its margins
    protected MinMaxSizesResult MeasurePart(LayoutBox part)
    {
        var builder = new ConstraintSpaceBuilder(Style, part.Style, Box.Tree, true, true) { AvailableBlockSize = AvailableSize.Block };
        var space = builder.Build();
        var result = BoxSizes.ComputeContribution(Style, part, space);
        var sizes = result.Sizes;
        sizes.Add(BoxEdges.ComputeMargins(space, part.Style, Direction).InlineSum);
        return new MinMaxSizesResult(sizes, result.DependsOnBlockConstraints);
    }

    // The widths of a box that is as wide as its widest part
    protected MinMaxSizesResult MeasureWidestPart()
    {
        var sizes = default(MinMaxSizes);
        var dependsOnBlockConstraints = false;
        foreach (var part in Parts)
        {
            var result = MeasurePart(part);
            sizes.Encompass(result.Sizes);
            dependsOnBlockConstraints |= result.DependsOnBlockConstraints;
        }

        sizes.Add(Edges.InlineSum);
        return new MinMaxSizesResult(sizes, dependsOnBlockConstraints);
    }

    protected static void AddSizes(ref MinMaxSizes sizes, MinMaxSizes other)
    {
        sizes.Minimum += other.Minimum;
        sizes.Maximum += other.Maximum;
    }

    // Whether the part is an operator that becomes as high as its neighbors.
    protected static bool GrowsVertically(LayoutBox part)
    {
        return part is LayoutFormula { CoreOperator.Operator: { IsStretchy: true, IsVertical: true } };
    }

    // Whether the part is an operator that becomes as wide as the parts above or below it.
    protected static bool GrowsHorizontally(LayoutBox part)
    {
        return part is LayoutFormula { CoreOperator.Operator: { IsStretchy: true, IsVertical: false } };
    }

    // Lays out the text of the box as a single line. The result is null if the text needs several
    // lines.
    protected LayoutResult? LayoutSingleLine()
    {
        var builder = new ConstraintSpaceBuilder(Direction, false)
        {
            IsContainerMeasuring = Space.IsMeasuring,
            InlineAutoBehavior = AutoSizeBehavior.StretchImplicit,
            AvailableSize = AvailableSize,
            SharesAnnotationSpace = Space.SharesAnnotationSpace,
        };
        var context = new LineLayoutContext(null, null);
        var line = Box.InlineContent.LayoutLine(builder.Build(), context);
        return line.Status is LayoutStatus.Success && context.Next is null
            ? line
            : null;
    }

    // The absolute boxes in a formula start in its upper corner. This has to happen before the size
    // is known.
    protected void AddAbsoluteBoxes()
    {
        foreach (var child in Box.Children)
        {
            if (child is LayoutBox { IsAbsolute: true } box)
            {
                Builder.AddAbsoluteBox(box, new StaticPosition(Edges.StartOffset));
            }
        }
    }

    // The distance of a part from the start if it is in the middle of the box
    protected LayoutUnit FindCenteredOffset(FormulaItem item)
    {
        return Edges.InlineStart + item.Margins.InlineStart + ((AvailableSize.Inline - item.OuterWidth) / 2);
    }

    // The distances from the upper edge of the box are those of the baseline and of the lower edge,
    // if the style does not define a height.
    protected void SetSize(LayoutUnit baseline, LayoutUnit intrinsicSize)
    {
        var inlineSize = Builder.InitialSize.Inline;
        Builder.FirstBaseline = baseline;
        Builder.LastBaseline = baseline;
        Builder.IntrinsicBlockSize = intrinsicSize;
        Builder.Size = new LogicalSize(inlineSize, BoxSizes.ComputeBlockSize(Space, Box, _borderPadding, intrinsicSize, inlineSize));
    }

    protected LayoutResult Build()
    {
        OutOfFlowLayout.Run(Builder);
        return Builder.Build();
    }

    protected LayoutResult Build(LayoutUnit baseline, LayoutUnit intrinsicSize)
    {
        SetSize(baseline, intrinsicSize);
        return Build();
    }
}
