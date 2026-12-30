// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Absolute;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;

namespace HyperText.Layout.Tables;

// Puts the rows of a section below each other, with the sizes from the plan of the table.
internal static class TableSectionLayoutAlgorithm
{
    public static LayoutResult Layout(LayoutTableSection section, ConstraintSpace space, BoxGeometry geometry, BreakInput input)
    {
        var table = space.TableOfSection!;
        var plan = table.Sections[space.TableIndex];
        var builder = new BoxFragmentBuilder(section, space, geometry, input);
        var breaks = builder.Breaks;
        var children = new ChildIterator(section, input.Token);
        var offset = default(LogicalOffset);
        var isFirst = true;
        var index = -1;
        while (children.MoveNext())
        {
            if (children.Current is not LayoutTableRow row)
            {
                continue;
            }

            if (input.EarlyBreak is not null && input.EarlyBreak.IsBefore(row))
            {
                ChildBreaks.AddBreakBefore(row, builder, BreakAppeal.Perfect, false);
                break;
            }

            index = children.Token is null
                ? index + 1
                : section.Children.IndexOf(row);
            var rowIndex = plan.StartRow + index;
            var isCollapsed = table.Rows[rowIndex].IsCollapsed;
            if (!isFirst && !isCollapsed)
            {
                offset.Block += table.BorderSpacing.Block;
            }

            var rowSpace = CreateRowSpace(table, rowIndex, builder);
            rowSpace.Fragmentainer = ChildBreaks.CreateSpace(builder, row, offset.Block);
            var result = row.Layout(rowSpace, new BreakInput(children.Token, input.EarlyBreak?.FindInside(row)));
            if (space.Fragmentainer is not null)
            {
                var pageOffset = BoxBreaks.GetOffset(builder, true) + offset.Block;
                var status = ChildBreaks.BreakBeforeIfNecessary(row, result, builder, pageOffset, !isFirst);
                if (status is BreakStatus.NeedsEarlierBreak)
                {
                    return builder.Abort(LayoutStatus.NeedsEarlierBreak);
                }

                if (status is BreakStatus.BrokeBefore)
                {
                    break;
                }
            }

            // Only a row that is nested too deeply does not have a baseline.
            builder.FirstBaseline ??= offset.Block + result.Box.FirstBaseline;
            builder.LastBaseline = offset.Block + result.Box.LastBaseline ?? builder.LastBaseline;
            builder.AddResult(result, offset);
            offset.Block += result.Fragment.GetSize(table.Direction).Block;
            builder.IntrinsicBlockSize = offset.Block;
            isFirst &= isCollapsed;
            if (breaks is { HasInflowBreakInside: true })
            {
                break;
            }
        }

        var blockSize = space.IsFixedBlockSize
            ? space.AvailableSize.Block
            : offset.Block + (input.Token?.ConsumedBlockSize ?? LayoutUnit.Zero);
        builder.Size = new LogicalSize(builder.Size.Inline, blockSize);
        if (BoxBreaks.IsInvolved(space, input.Token))
        {
            breaks!.HasSeenAllChildren = !children.MoveNext();
            BoxBreaks.Finish(builder);
        }

        OutOfFlowLayout.Run(builder);
        return builder.Build();
    }

    private static ConstraintSpace CreateRowSpace(TableConstraints table, int rowIndex, BoxFragmentBuilder section)
    {
        var builder = new ConstraintSpaceBuilder(table.Direction, true)
        {
            AvailableSize = new LogicalSize(section.Size.Inline, LayoutUnit.Indefinite),
            IsFixedInlineSize = true,
        };
        var space = builder.Build();
        space.IsMeasuring = section.Space.IsMeasuring;
        space.SharesAnnotationSpace = section.Space.SharesAnnotationSpace;
        space.TableOfRow = table;
        space.TableIndex = rowIndex;
        return space;
    }
}
