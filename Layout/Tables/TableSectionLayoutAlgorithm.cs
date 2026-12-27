// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using Std.Html.Layout.Absolute;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Sizing;

namespace Std.Html.Layout.Tables;

// Puts the rows of a section below each other, with the sizes from the plan of the table.
internal static class TableSectionLayoutAlgorithm
{
    public static LayoutResult Layout(LayoutTableSection section, ConstraintSpace space, BoxGeometry geometry)
    {
        var table = space.TableOfSection!;
        var plan = table.Sections[space.TableIndex];
        var builder = new BoxFragmentBuilder(section, space, geometry);
        var offset = default(LogicalOffset);
        var isFirst = true;
        for (var i = 0; i < section.Children.Count; i++)
        {
            var rowIndex = plan.StartRow + i;
            var isCollapsed = table.Rows[rowIndex].IsCollapsed;
            if (!isFirst && !isCollapsed)
            {
                offset.Block += table.BorderSpacing.Block;
            }

            var spaceBuilder = new ConstraintSpaceBuilder(table.Direction, true)
            {
                AvailableSize = new LogicalSize(builder.Size.Inline, LayoutUnit.Indefinite),
                IsFixedInlineSize = true,
            };
            var rowSpace = spaceBuilder.Build();
            rowSpace.IsMeasuring = space.IsMeasuring;
            rowSpace.TableOfRow = table;
            rowSpace.TableIndex = rowIndex;
            var result = ((LayoutTableRow)section.Children[i]).Layout(rowSpace);
            builder.FirstBaseline ??= offset.Block + result.Box.FirstBaseline!.Value;
            builder.LastBaseline = offset.Block + result.Box.LastBaseline!.Value;
            builder.AddResult(result, offset);
            offset.Block += result.Fragment.GetSize(table.Direction).Block;
            isFirst &= isCollapsed;
        }

        var blockSize = space.IsFixedBlockSize
            ? space.AvailableSize.Block
            : offset.Block;
        builder.IntrinsicBlockSize = offset.Block;
        builder.Size = new LogicalSize(builder.Size.Inline, blockSize);
        OutOfFlowLayout.Run(builder);
        return builder.Build();
    }
}
