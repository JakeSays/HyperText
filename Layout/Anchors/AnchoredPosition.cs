// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Anchors;

namespace HyperText.Layout.Anchors;

// What anchors change about the place of an absolute box
internal sealed class AnchoredPosition
{
    private readonly PositionArea? _positionArea;

    // The part of the container that the box can use. If the container can scroll, that is all of
    // its content.
    public PhysicalRect Area { get; }

    // The area that a box can overlap if its own one is too small
    public PhysicalRect LimitArea { get; }

    // The middle of the default anchor, from the corner of the area. The value is null if the
    // anchor is missing.
    public PhysicalOffset? Center { get; }

    // Whether the area is a part of the grid around the anchor.
    public bool HasPositionArea => _positionArea is not null;

    public AnchoredPosition(PhysicalRect area, PhysicalRect limitArea, PositionArea? positionArea, PhysicalOffset? center)
    {
        Area = area;
        LimitArea = limitArea;
        _positionArea = positionArea;
        Center = center;
    }

    // The alignment for the word "normal". A box beside an anchor is as close to it as possible.
    public BoxAlignment FindNormalAlignment(ComputedStyle style, bool isInline, CssWritingDirection container)
    {
        if (_positionArea is not { } area)
        {
            return new BoxAlignment(CssValueKeyword.Normal);
        }

        var startSide = isInline
            ? CssLogicalSide.InlineStart
            : CssLogicalSide.BlockStart;
        var endSide = isInline
            ? CssLogicalSide.InlineEnd
            : CssLogicalSide.BlockEnd;
        var hasStart = !style.FindInset(container.Resolve(startSide)).IsAuto;
        var hasEnd = !style.FindInset(container.Resolve(endSide)).IsAuto;
        if (hasStart != hasEnd)
        {
            // The box stays at the side with a distance, whatever its size is.
            var fixedSide = hasStart
                ? CssValueKeyword.Start
                : CssValueKeyword.End;
            return new BoxAlignment(fixedSide, CssValueKeyword.Unsafe);
        }

        var isHorizontal = isInline == container.IsHorizontal;
        var isReversed = container.IsReversed(isHorizontal);
        var span = isHorizontal
            ? area.Horizontal
            : area.Vertical;
        switch (span)
        {
            case AreaSpan.All:
                return new BoxAlignment(CssValueKeyword.AnchorCenter);
            case AreaSpan.Center:
                return new BoxAlignment(CssValueKeyword.Center);
            case AreaSpan.Start:
            case AreaSpan.StartToCenter:
                var sideAfterBox = isReversed
                    ? CssValueKeyword.Start
                    : CssValueKeyword.End;
                return new BoxAlignment(sideAfterBox);
            case AreaSpan.CenterToEnd:
            case AreaSpan.End:
                var sideBeforeBox = isReversed
                    ? CssValueKeyword.End
                    : CssValueKeyword.Start;
                return new BoxAlignment(sideBeforeBox);
            default:
                throw new InvalidOperationException("The area is not defined.");
        }
    }
}
