// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;

namespace Std.Html.Painting.Layers;

// Finds the boxes that are drawn separately from the usual order. The search for the box under the mouse needs the same order.
internal static class LayerCollector
{
    // All layers in a stacking context that are not in another one, from the lowest to the highest.
    public static List<PaintLayer> Collect(PaintLayer parent)
    {
        var layers = new List<PaintLayer>();
        if (parent.ItemIndex is { } index)
        {
            CollectInLines(parent.Box, parent.Offset, null, index + 1, index + 1 + parent.Box.Lines[index].DescendantCount, layers);
        }
        else
        {
            CollectInBox(parent.Box, parent.Offset, null, layers);
        }

        if (layers.Count < 2)
        {
            return layers;
        }

        // Layers with the same index stay in the order of the document.
        var sortedLayers = new List<PaintLayer>(layers.Count);
        foreach (var layerIndex in FindIndices(layers))
        {
            sortedLayers.AddRange(layers.FindAll(layer => layer.Index == layerIndex));
        }

        return sortedLayers;
    }

    private static SortedSet<int> FindIndices(List<PaintLayer> layers)
    {
        var indices = new SortedSet<int>();
        foreach (var layer in layers)
        {
            indices.Add(layer.Index);
        }

        return indices;
    }

    private static void CollectInBox(BoxFragment box, PhysicalOffset offset, ClipChain? clips, List<PaintLayer> layers)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        var contentClips = BoxClips.FindOverflowClip(box, offset) is { } shape
            ? new ClipChain(clips, shape)
            : clips;
        foreach (var child in box.Children)
        {
            Add(child.Fragment, offset + child.Offset, contentClips, layers);
        }

        CollectInLines(box, offset, contentClips, 0, box.Lines.Length, layers);
    }

    private static void CollectInLines(BoxFragment block, PhysicalOffset offset, ClipChain? clips, int start, int end, List<PaintLayer> layers)
    {
        var i = start;
        while (i < end)
        {
            var item = block.Lines[i];
            if (item.Box is not { } box)
            {
                i++;
                continue;
            }

            if (!box.IsInlineBox)
            {
                Add(box, offset + item.Rect.Offset, clips, layers);
                i += item.DescendantCount + 1;
                continue;
            }

            if (StackingRules.IsLayer(item.Node))
            {
                layers.Add(new PaintLayer(block, offset, i, clips));
            }

            i += StackingRules.IsStackingContext(item.Node)
                ? item.DescendantCount + 1
                : 1;
        }
    }

    private static void Add(BoxFragment box, PhysicalOffset offset, ClipChain? clips, List<PaintLayer> layers)
    {
        if (StackingRules.IsLayer(box.Node))
        {
            layers.Add(new PaintLayer(box, offset, null, clips));
        }

        if (!StackingRules.IsStackingContext(box.Node))
        {
            var contentClips = BoxClips.FindClip(box, offset) is { } clip
                ? new ClipChain(clips, clip)
                : clips;
            CollectInBox(box, offset, contentClips, layers);
        }
    }
}
