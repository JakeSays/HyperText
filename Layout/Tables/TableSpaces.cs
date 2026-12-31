// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Tables;

// Creates the spaces for the captions and the sections of a table.
internal static class TableSpaces
{
    public static ConstraintSpace CreateForCaption(LayoutTable table, LayoutBox caption, LayoutUnit inlineSize, bool isMeasuring)
    {
        var builder = new ConstraintSpaceBuilder(table.Style, caption.Style, table.Tree, true)
        {
            IsContainerMeasuring = isMeasuring,
            AvailableSize = new LogicalSize(inlineSize, LayoutUnit.Indefinite),
            InlineAutoBehavior = AutoSizeBehavior.StretchImplicit,
        };
        return builder.Build();
    }

    // The height only matters for an empty section, which can still share in the height of the
    // table.
    public static ConstraintSpace CreateForSection(BoxFragmentBuilder table, TableConstraints plan, int index, LayoutUnit blockSize)
    {
        var hasRows = plan.Sections[index].RowCount > 0;
        var inlineSize = (table.Size.Inline - table.Edges.InlineSum - (plan.BorderSpacing.Inline * 2)).ClampNegativeToZero();
        var availableBlockSize = hasRows
            ? LayoutUnit.Indefinite
            : blockSize;
        var builder = new ConstraintSpaceBuilder(plan.Direction, true)
        {
            AvailableSize = new LogicalSize(inlineSize, availableBlockSize),
            PercentageSize = new LogicalSize(inlineSize, LayoutUnit.Indefinite),
            IsFixedInlineSize = true,
            IsFixedBlockSize = !hasRows,
        };
        var space = builder.Build();
        space.IsMeasuring = table.Space.IsMeasuring;
        space.SharesAnnotationSpace = table.Space.SharesAnnotationSpace;
        space.TableOfSection = plan;
        space.TableIndex = index;
        return space;
    }
}
