// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;

namespace HyperText.Layout.Layers;

// Finds the boxes that are drawn separately from the usual order. The search for the box under the
// mouse needs the same order. An object is for one drawing or one search, which start at the
// outermost layer.
internal sealed class LayerCollector
{
    // The fragment of an absolute box belongs to the container that defines its position. This can
    // be outside the stacking context that the box belongs to, such as an element with
    // "opacity". These are the boxes for such stacking contexts.
    private readonly Dictionary<LayoutNode, List<PaintLayer>> _innerLayers = [];

    // The smallest number of clips around these boxes, for all stacking contexts that contain them
    private readonly Dictionary<LayoutNode, int> _innerClipCounts = [];

    // The boxes with the property "clip" that are found so far. The property also cuts fixed boxes,
    // whose container is outside.
    private readonly Dictionary<LayoutNode, BoxClip> _cutBoxes = [];

    // The number of boxes that are invisible at their current place
    private int _hiddenCount;

    // All layers in a stacking context that are not in another one, from the lowest to the highest.
    public List<PaintLayer> Collect(PaintLayer parent)
    {
        var layers = new List<PaintLayer>();
        if (!parent.IsBelowOtherPart && _innerLayers.Remove(parent.Node, out var innerLayers))
        {
            layers.AddRange(innerLayers);
        }

        var innerCount = layers.Count;
        if (parent.LineParts is { } lineParts)
        {
            CollectInParts(parent, lineParts, parent.ContentClips, layers);
        }
        else if (parent.Kind is PaintLayerKind.Box)
        {
            CollectInBox(parent.Box, parent.Offset, parent.ContentClips, layers);
        }

        SetOuterClipCount(layers, innerCount, parent.ClipCount);
        return Finish(layers, parent, false);
    }

    // An absolute box can be outside the clips around the stacking context that it belongs to.
    // The clips then only apply to the rest of this context.
    public void SeparateClips(PaintLayer layer)
    {
        if (layer.Clips is not null
            && !layer.IsBelowOtherPart
            && _innerClipCounts.TryGetValue(layer.Node, out var count)
            && count < layer.ClipCount)
        {
            layer.MoveClipsToContent();
        }
    }

    // The same for the parts of a box on several printed pages. The caller does not cut off
    // anything here, so the layers have to do it.
    public List<PaintLayer> Collect(List<PaintLayer> parts)
    {
        var layers = new List<PaintLayer>();
        if (parts.Count == 0)
        {
            return layers;
        }

        if (!parts[^1].IsBelowOtherPart && _innerLayers.Remove(parts[0].Node, out var innerLayers))
        {
            layers.AddRange(innerLayers);
        }

        var innerCount = layers.Count;
        foreach (var part in parts)
        {
            var clips = BoxClips.FindClip(part.Box, part.Offset) is { } clip
                ? new ClipChain(part.Clips, clip)
                : part.Clips;
            CollectInBox(part.Box, part.Offset, clips, layers);
        }

        SetOuterClipCount(layers, innerCount, parts[0].OuterClipCount);
        return Finish(layers, parts[0], parts.Count > 1);
    }

    private static void SetOuterClipCount(List<PaintLayer> layers, int start, int count)
    {
        for (var i = start; i < layers.Count; i++)
        {
            layers[i].OuterClipCount = count;
        }
    }

    // The outermost stacking context around a box, among those in another one. The others only
    // matter when the painter arrives there. A box can only be in an inner one if it is absolute or
    // inside an absolute box.
    private static LayoutNode FindInnerContext(LayoutNode box, LayoutNode context)
    {
        var result = context;
        if (box == context)
        {
            // These are the scroll bars of the stacking context.
            return result;
        }

        for (var node = (LayoutNode?)box.Parent; node is not null && node != context; node = node.Parent)
        {
            if (StackingRules.IsStackingContext(node))
            {
                result = node;
            }
        }

        return result;
    }

    private void CollectInBox(BoxFragment box, PhysicalOffset offset, ClipChain? clips, List<PaintLayer> layers)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        var start = layers.Count;
        var contentClips = BoxClips.FindOverflowClip(box, offset) is { } shape
            ? new ClipChain(clips, shape)
            : clips;
        foreach (var child in box.Children)
        {
            var fragment = child.Fragment;
            if (fragment.LacksLayers)
            {
                continue;
            }

            var layerCount = layers.Count;
            var cutCount = _cutBoxes.Count;
            var hiddenCount = _hiddenCount;
            Add(fragment, offset + child.Offset, contentClips, layers);

            // In a large document, most blocks do not contain any layer, and this stays so until
            // they change. A hidden box can become visible although it did not change.
            fragment.LacksLayers = layers.Count == layerCount && _cutBoxes.Count == cutCount && _hiddenCount == hiddenCount;
        }

        Dictionary<LayoutNode, PaintLayer>? elements = null;
        CollectInLines(box, offset, contentClips, 0, box.Lines.Length, layers, ref elements);
        if (ScrollbarRules.AreOnTop(box))
        {
            var index = 0;
            for (var i = start; i < layers.Count; i++)
            {
                index = int.Max(index, layers[i].Index);
            }

            layers.Add(PaintLayer.CreateForScrollbars(box, offset, clips, index));
        }
    }

    // The same for an inline element
    private void CollectInParts(PaintLayer parent, List<int> lineParts, ClipChain? clips, List<PaintLayer> layers)
    {
        Dictionary<LayoutNode, PaintLayer>? elements = null;
        foreach (var index in lineParts)
        {
            var end = index + 1 + parent.Box.Lines[index].DescendantCount;
            CollectInLines(parent.Box, parent.Offset, clips, index + 1, end, layers, ref elements);
        }
    }

    // All lines of an inline element belong to the same layer. The dictionary contains the elements
    // of the block that are found so far.
    private void CollectInLines(
        BoxFragment block,
        PhysicalOffset offset,
        ClipChain? clips,
        int start,
        int end,
        List<PaintLayer> layers,
        ref Dictionary<LayoutNode, PaintLayer>? elements)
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
                elements ??= [];
                if (elements.TryGetValue(item.Node, out var layer))
                {
                    layer.LineParts!.Add(i);
                }
                else
                {
                    layer = new PaintLayer(block, offset, i, clips);
                    elements.Add(item.Node, layer);
                    layers.Add(layer);
                }
            }

            i += StackingRules.IsStackingContext(item.Node)
                ? item.DescendantCount + 1
                : 1;
        }
    }

    private void Add(BoxFragment box, PhysicalOffset offset, ClipChain? clips, List<PaintLayer> layers)
    {
        if (box.Node is { IsAbsolute: true, IsInHiddenBox: true })
        {
            // The box is invisible because of its anchor, or because it is too large.
            _hiddenCount++;
            return;
        }

        if (StackingRules.IsLayer(box.Node))
        {
            layers.Add(new PaintLayer(box, offset, null, clips));
        }

        var contentClips = clips;
        if (BoxClips.FindClip(box, offset) is { } clip)
        {
            _cutBoxes[box.Node] = clip;
            contentClips = new ClipChain(clips, clip);
        }

        if (!StackingRules.IsStackingContext(box.Node))
        {
            CollectInBox(box, offset, contentClips, layers);
        }
    }

    // Finds the layers that belong to the context, and their order. Several parts of the context
    // are in the order of the pages.
    private List<PaintLayer> Finish(List<PaintLayer> layers, PaintLayer parent, bool hasSeveralParts)
    {
        if (!layers.Exists(static layer => layer.Node.IsAbsolute))
        {
            return Sort(layers, hasSeveralParts);
        }

        var context = parent.Node;
        var ownLayers = new List<PaintLayer>(layers.Count);
        var emptyElements = new List<LayoutInline>();
        foreach (var layer in layers)
        {
            var owner = FindInnerContext(layer.Node, context);
            if (owner == context)
            {
                CutFixedBox(layer);
                ownLayers.Add(layer);
                continue;
            }

            AddClipCount(layer, context);
            if (_innerLayers.TryGetValue(owner, out var innerLayers))
            {
                innerLayers.Add(layer);
                continue;
            }

            _innerLayers.Add(owner, [layer]);
            if (owner is LayoutInline inline && !layers.Exists(other => other.Node == inline))
            {
                emptyElements.Add(inline);
            }
        }

        foreach (var element in emptyElements)
        {
            ownLayers.Add(PaintLayer.CreateForEmptyElement(element, parent.Box, parent.Offset));
        }

        MarkLastParts(ownLayers);
        return Sort(ownLayers, true);
    }

    // The container of a box always applies its own clip, so only the boxes between the two matter.
    private void CutFixedBox(PaintLayer layer)
    {
        if (_cutBoxes.Count == 0 || layer.Node.Style.Box.Position is not CssValueKeyword.Fixed)
        {
            return;
        }

        for (var node = layer.Node.Parent; node is { ContainsFixedBoxes: false }; node = node.Parent)
        {
            if (_cutBoxes.TryGetValue(node, out var clip))
            {
                layer.AddClip(clip);
            }
        }
    }

    private void AddClipCount(PaintLayer layer, LayoutNode context)
    {
        var count = layer.ClipCount;
        for (var node = (LayoutNode?)layer.Node.Parent; node is not null && node != context; node = node.Parent)
        {
            if (!StackingRules.IsStackingContext(node))
            {
                continue;
            }

            if (_innerClipCounts.TryGetValue(node, out var smallest) && smallest <= count)
            {
                // The contexts around this one have the smaller number as well.
                return;
            }

            _innerClipCounts[node] = count;
        }
    }

    private static void MarkLastParts(List<PaintLayer> layers)
    {
        var nodes = new HashSet<LayoutNode>();
        for (var i = layers.Count - 1; i >= 0; i--)
        {
            layers[i].IsBelowOtherPart = layers[i].IsStackingContext && !nodes.Add(layers[i].Node);
        }
    }

    // Layers with the same index have the order of the document. The list can have another one,
    // because absolute boxes are after all others in their container.
    private static List<PaintLayer> Sort(List<PaintLayer> layers, bool hasOtherOrder)
    {
        if (layers.Count < 2)
        {
            return layers;
        }

        if (!hasOtherOrder)
        {
            return [.. layers.OrderBy(static layer => layer.Index)];
        }

        var root = layers[0].Node;
        while (root.Parent is { } parent)
        {
            root = parent;
        }

        root.NumberDescendants();
        return [.. layers.OrderBy(static layer => layer.Index).ThenBy(static layer => layer.Order)];
    }
}
