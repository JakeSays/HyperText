// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Forms;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Blocks;

// Places the hint of a text field over its empty text.
internal sealed partial class BlockLayoutAlgorithm
{
    // Returns the position after the hint. The hint only makes the field higher if the field
    // depends on its content.
    private InflowPosition PlacePlaceholder(LayoutBlock placeholder, InflowPosition position)
    {
        var isFixed = _style.Rare.FieldSizing is CssValueKeyword.Fixed;
        var availableSize = _childAvailableSize;
        if (isFixed && _builder.Children is [{ Fragment: BoxFragment { Children: [var view, ..] } field }, ..] && field.Style.Box.Display.Inside is CssValueKeyword.Flex)
        {
            // A button beside the text also limits the hint.
            availableSize.Inline = view.Fragment.GetSize(_space.Direction).Inline;
        }

        var isNew = placeholder.CreatesFormattingContext;
        var childData = ComputeChildData(position, placeholder, isNew, null);
        var result = placeholder.Layout(CreateChildSpace(placeholder, null, childData, availableSize, isNew, childData.EstimatedOffset.Block));
        if (result.Status is not LayoutStatus.Success)
        {
            return position;
        }

        var offset = _edges.StartOffset;
        if (_builder.FirstBaseline is { } baseline && result.Box.FirstBaseline is { } ownBaseline && _box.Traits is TextFieldTraits)
        {
            offset.Block = baseline - ownBaseline;
            if (!isFixed && offset.Block < _edges.BlockStart)
            {
                // The hint is higher than the text, so the text moves down.
                var newBaseline = ownBaseline + _edges.BlockStart;
                var first = _builder.Children[0];
                _builder.Children[0] = new LogicalChild(first.Fragment, first.Offset + new LogicalOffset(LayoutUnit.Zero, newBaseline - baseline));
                _builder.FirstBaseline = newBaseline;
                _builder.LastBaseline = newBaseline;
                offset.Block = _edges.BlockStart;
            }
        }

        _builder.AddResult(result, offset);
        if (isFixed)
        {
            return position;
        }

        var end = offset.Block + result.Fragment.GetSize(_space.Direction).Block;
        return position.MoveTo(LayoutUnit.Max(position.BlockOffset, end), position.MarginStrut);
    }
}
