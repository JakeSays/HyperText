// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Tables;

// The rows of a table section that are on this page, for the borders between them
internal sealed class SectionRows
{
    // The number of the first row in the table
    public int Start { get; }

    // The start of each row in the section, and the end of the last one. An empty section has an
    // empty list.
    public List<LayoutUnit> Offsets { get; } = [];

    // Whether the first row started on the previous page, and whether the last one continues on the
    // next page.
    public bool IsStartBroken { get; }

    public bool IsEndBroken { get; }

    public SectionRows(BoxFragment section, int sectionStart)
    {
        var direction = section.Style.Direction;
        var container = (LayoutTableSection)section.Node;
        BoxFragment? first = null;
        BoxFragment? last = null;
        var end = LayoutUnit.Zero;
        foreach (var child in section.OriginalChildren)
        {
            if (child.Fragment.Node is not LayoutTableRow row)
            {
                continue;
            }

            first ??= child.Fragment;
            last = child.Fragment;
            if (child.Fragment.Part is { IsPastEnd: true })
            {
                continue;
            }

            if (Offsets.Count == 0)
            {
                Start = sectionStart + container.Children.IndexOf(row);
            }

            var rect = direction.ToLogical(new PhysicalRect(child.Offset, child.Fragment.Size), section.Size);
            Offsets.Add(rect.Offset.Block);
            end = rect.Offset.Block + rect.Size.Block;
        }

        if (Offsets.Count > 0)
        {
            Offsets.Add(end);
        }

        IsStartBroken = first?.Part is { IsFirst: false };
        IsEndBroken = last?.Part?.Token is { IsBreakInside: true, IsAtBlockEnd: false };
    }
}
