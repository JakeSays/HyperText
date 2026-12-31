// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Css;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Forms;

// The height of a list with several visible options. Each option counts as if it was as high as the
// highest one.
internal sealed class ListBoxTraits : FieldTraits
{
    // The padding below the text of an option
    private const int UsualBottomSpace = 1;

    private readonly int _visibleCount;

    public ListBoxTraits(int visibleCount)
    {
        _visibleCount = visibleCount;
    }

    public override LayoutUnit FindBlockSize(LayoutBlock box, bool hasChildSizes)
    {
        if (box.Style.Rare.FieldSizing is not CssValueKeyword.Fixed || !hasChildSizes)
        {
            return LayoutUnit.Indefinite;
        }

        var metrics = box.Tree.Fonts.GetMetrics(box.Style);
        var usualHeight = metrics.Ascent + metrics.Descent + LayoutUnit.FromPixels(UsualBottomSpace);
        var items = new List<LayoutBox>();
        AddItems(box, items);
        if (items.Count == 0 || box.Containment.HasFlag(Containment.Size))
        {
            return usualHeight * _visibleCount;
        }

        var height = LayoutUnit.Zero;
        foreach (var item in items)
        {
            var itemHeight = item.LatestResult?.Fragment.GetSize(box.Style.Direction).Block ?? usualHeight;
            height = LayoutUnit.Max(height, itemHeight);
        }

        return height * _visibleCount;
    }

    // The options, the labels of the groups, and the lines between them
    private static void AddItems(LayoutContainer container, List<LayoutBox> items)
    {
        foreach (var child in container.Children)
        {
            if (child is not LayoutBox box)
            {
                continue;
            }

            var isLabel = box is { Source: OptionGroupElement, PseudoElement: not null };
            if (isLabel || box.Source is OptionElement or HtmlElement { Tag: HtmlTag.Hr })
            {
                items.Add(box);
            }
            else
            {
                AddItems(box, items);
            }
        }
    }
}
