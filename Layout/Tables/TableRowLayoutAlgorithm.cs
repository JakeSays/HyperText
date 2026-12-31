// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Absolute;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;

namespace HyperText.Layout.Tables;

// Puts the cells of a row beside each other, with the sizes from the plan of the table.
internal static class TableRowLayoutAlgorithm
{
    public static LayoutResult Layout(LayoutTableRow row, ConstraintSpace space, BoxGeometry geometry)
    {
        var plan = space.TableOfRow!.Rows[space.TableIndex];
        var builder = new BoxFragmentBuilder(row, space, geometry) { IsHidden = plan.IsCollapsed };
        var baseline = plan.Baseline;
        if (baseline is null)
        {
            // The height of the row has an influence on the baseline, so the first layout only
            // serves to find it.
            baseline = LayoutCells(row, space, geometry, null, null).GetBaseline(plan.BlockSize);
        }

        var rowBaseline = LayoutCells(row, space, geometry, baseline, builder);
        builder.IntrinsicBlockSize = LayoutUnit.Zero;
        builder.Size = new LogicalSize(builder.Size.Inline, plan.BlockSize);
        var finalBaseline = rowBaseline.GetBaseline(plan.BlockSize);
        builder.FirstBaseline = finalBaseline;
        builder.LastBaseline = finalBaseline;
        OutOfFlowLayout.Run(builder);
        return builder.Build();
    }

    private static TableRowBaseline LayoutCells(
        LayoutTableRow row,
        ConstraintSpace space,
        BoxGeometry geometry,
        LayoutUnit? baseline,
        BoxFragmentBuilder? builder)
    {
        var table = space.TableOfRow!;
        var plan = table.Rows[space.TableIndex];
        var tableStyle = ((LayoutTable)row.Parent!.Parent!).Style;
        var rowBaseline = default(TableRowBaseline);
        for (var i = 0; i < row.Children.Count; i++)
        {
            var cell = (LayoutTableCell)row.Children[i];
            var cellPlan = table.Cells[plan.StartCell + i];
            var spansRows = !cellPlan.SpanBlockSize.IsIndefinite;
            var blockSize = spansRows
                ? cellPlan.SpanBlockSize
                : plan.BlockSize;
            var cellSpace = TableCellSpaces.Create(
                cell,
                tableStyle,
                cellPlan.Borders,
                table.Columns,
                cellPlan.StartColumn,
                blockSize,
                geometry.BorderBoxSize.Inline,
                baseline,
                cellPlan.IsInitialBlockSizeIndefinite,
                table.HasBlockSize,
                false);
            cellSpace.IsMeasuring = space.IsMeasuring;
            cellSpace.SharesAnnotationSpace = space.SharesAnnotationSpace;
            var result = cell.Layout(cellSpace);
            var offset = table.Columns[cellPlan.StartColumn].Offset - table.BorderSpacing.Inline;
            builder?.AddResult(result, new LogicalOffset(offset, LayoutUnit.Zero));
            rowBaseline.Add(result.Box, table.Direction, spansRows, cellPlan.HasPercentageDescendant);
        }

        return rowBaseline;
    }
}
