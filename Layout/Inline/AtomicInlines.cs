// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Forms;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Text;

namespace HyperText.Layout.Inline;

// Boxes that behave like a character of the text, such as images and "inline-block".
internal static class AtomicInlines
{
    public static LayoutResult Layout(LayoutBox box, LayoutBlock container, ConstraintSpace space, bool usesInlineBlockBaseline)
    {
        var builder = new ConstraintSpaceBuilder(container.Style, box.Style, box.Tree, true)
        {
            IsContainerMeasuring = space.IsMeasuring,
            AvailableSize = space.AvailableSize,
            PercentageSize = box.Kind is LayoutBoxKind.Replaced
                ? space.ReplacedChildPercentageSize
                : space.PercentageSize,
            SharesAnnotationSpace = space.SharesAnnotationSpace,
        };
        var childSpace = builder.Build();
        childSpace.UsesInlineBlockBaseline = usesInlineBlockBaseline;
        return box.Layout(childSpace);
    }

    // The height of the box with its margins above and below the baseline of the line. A box that lacks a baseline of its own
    // stands on that of the line.
    public static LineMetrics GetMetrics(BoxFragment fragment, CssWritingDirection direction, BoxStrut margins, bool hasCentralBaseline)
    {
        var size = fragment.GetSize(direction).Block;
        if (FindBaseline(fragment, direction) is not { } baseline)
        {
            var outerSpace = FindOuterSpace(fragment, direction, margins);
            var innerSize = size + margins.BlockSum - outerSpace.BlockSum;
            var metrics = hasCentralBaseline
                ? new LineMetrics(innerSize - (innerSize / 2), innerSize / 2)
                : new LineMetrics(innerSize, LayoutUnit.Zero);
            return new LineMetrics(metrics.Ascent + outerSpace.BlockStart, metrics.Descent + outerSpace.BlockEnd);
        }

        var ascent = direction.HasFlippedLines
            ? size - baseline
            : baseline;
        return new LineMetrics(ascent + margins.BlockStart, size - ascent + margins.BlockEnd);
    }

    // The part of the box that can be below the baseline. For most boxes, not even the margin is.
    private static BoxStrut FindOuterSpace(BoxFragment fragment, CssWritingDirection direction, BoxStrut margins)
    {
        var edge = fragment.Node is LayoutBlock { Traits: { } traits }
            ? traits.BaselineEdge
            : BaselineEdge.Margin;
        switch (edge)
        {
            case BaselineEdge.Margin:
                return default;
            case BaselineEdge.Border:
                return margins;
            case BaselineEdge.Content:
                var borderPadding = direction.ToLogical(fragment.Borders + fragment.Padding);
                return margins + borderPadding.FlipBlock(direction.HasFlippedLines);
            default:
                throw new InvalidOperationException("The edge is not defined.");
        }
    }

    private static LayoutUnit? FindBaseline(BoxFragment fragment, CssWritingDirection direction)
    {
        if (fragment.Style.Text.WritingMode != direction.WritingMode)
        {
            return null;
        }

        switch (fragment.Style.Geometry.BaselineSource)
        {
            case CssValueKeyword.Auto:
                if (fragment.SynthesizesInlineBaseline)
                {
                    return null;
                }

                return fragment.UsesLastBaseline
                    ? fragment.LastBaseline
                    : fragment.FirstBaseline;
            case CssValueKeyword.First:
                return fragment.FirstBaseline;
            case CssValueKeyword.Last:
                return fragment.LastBaseline;
            default:
                throw new InvalidOperationException("The value of the property \"baseline-source\" is not defined.");
        }
    }
}
