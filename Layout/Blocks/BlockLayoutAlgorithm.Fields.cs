// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using Std.Html.Css;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Forms;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;

namespace Std.Html.Layout.Blocks;

// Places the hint of a text field over its empty text.
internal sealed partial class BlockLayoutAlgorithm
{
    // Returns the position after the hint. The hint only makes the field higher if the field depends on its content.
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
        var childData = ComputeChildData(position, placeholder, isNew);
        var result = placeholder.Layout(CreateChildSpace(placeholder, childData, availableSize, isNew));
        if (result.Status is not LayoutStatus.Success)
        {
            return position;
        }

        var offset = _borderPadding.StartOffset;
        if (_builder.FirstBaseline is { } baseline && result.Box.FirstBaseline is { } ownBaseline && _box.Traits is TextFieldTraits)
        {
            offset.Block = baseline - ownBaseline;
            if (!isFixed && offset.Block < _borderPadding.BlockStart)
            {
                // The hint is higher than the text, so the text moves down.
                var newBaseline = ownBaseline + _borderPadding.BlockStart;
                var first = _builder.Children[0];
                _builder.Children[0] = new LogicalChild(first.Fragment, first.Offset + new LogicalOffset(LayoutUnit.Zero, newBaseline - baseline));
                _builder.FirstBaseline = newBaseline;
                _builder.LastBaseline = newBaseline;
                offset.Block = _borderPadding.BlockStart;
            }
        }

        _builder.AddResult(result, offset);
        if (isFixed)
        {
            return position;
        }

        var end = offset.Block + result.Fragment.GetSize(_space.Direction).Block;
        return new InflowPosition(LayoutUnit.Max(position.BlockOffset, end), position.MarginStrut, position.HadSelfCollapsingClearance);
    }
}
