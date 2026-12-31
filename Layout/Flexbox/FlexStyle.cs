// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Values;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Flexbox;

// The properties of a flexbox. The old value "-webkit-box" of the property "display" has properties
// of its own, which mean the same in most cases.
internal sealed class FlexStyle
{
    private readonly ComputedStyle _style;
    private readonly CssWritingDirection _direction;

    public bool IsWebkitBox { get; }

    // Whether the items are below each other.
    public bool IsColumn { get; }

    // Whether the first item is at the end.
    public bool IsReversed { get; }

    // Whether the first line is at the end.
    public bool IsWrapReversed { get; }

    public bool HasSeveralLines { get; }

    // Whether the items follow each other horizontally on the screen. This also depends on the
    // direction of the text.
    public bool IsHorizontal { get; }

    // The number of lines whose lengths should be nearly the same, or null if each line contains as
    // many items as possible.
    public int? BalancedLineCount { get; }

    public FlexStyle(ComputedStyle style)
    {
        _style = style;
        _direction = style.Direction;
        var flex = style.Flex;
        IsWebkitBox = style.Box.Display.Inside is CssValueKeyword.WebkitBox;
        if (IsWebkitBox)
        {
            IsColumn = flex.WebkitBoxOrient is CssValueKeyword.Vertical;
            IsReversed = flex.WebkitBoxDirection is CssValueKeyword.Reverse;
        }
        else
        {
            IsColumn = flex.FlexDirection is CssValueKeyword.Column or CssValueKeyword.ColumnReverse;
            IsReversed = flex.FlexDirection is CssValueKeyword.RowReverse or CssValueKeyword.ColumnReverse;
            IsWrapReversed = HasWord(flex.FlexWrap, CssValueKeyword.WrapReverse);
            HasSeveralLines = !HasWord(flex.FlexWrap, CssValueKeyword.Nowrap);
            BalancedLineCount = HasWord(flex.FlexWrap, CssValueKeyword.Balance)
                ? flex.FlexLineCount
                : null;
        }

        IsHorizontal = _direction.IsHorizontal != IsColumn;
    }

    public int GetOrder(ComputedStyle item)
    {
        return IsWebkitBox
            ? item.Flex.WebkitBoxOrdinalGroup
            : item.Flex.Order;
    }

    public float GetGrow(ComputedStyle item)
    {
        return IsWebkitBox
            ? MathF.Max(item.Flex.WebkitBoxFlex, 0)
            : item.Flex.FlexGrow;
    }

    public float GetShrink(ComputedStyle item)
    {
        return IsWebkitBox
            ? MathF.Max(item.Flex.WebkitBoxFlex, 0)
            : item.Flex.FlexShrink;
    }

    // Where the items of a line are, if they do not fill it. The words "left" and "right" become
    // logical ones.
    public BoxAlignment ResolveJustifyContent()
    {
        if (IsWebkitBox)
        {
            return new BoxAlignment(_style.Flex.WebkitBoxPack switch
            {
                CssValueKeyword.Center => CssValueKeyword.Center,
                CssValueKeyword.Justify => CssValueKeyword.SpaceBetween,
                CssValueKeyword.Start => CssValueKeyword.FlowStart,
                CssValueKeyword.End => CssValueKeyword.FlowEnd,
                _ => throw new InvalidOperationException("The value of the property \"-webkit-box-pack\" is not defined."),
            });
        }

        var alignment = BoxAlignment.Create(_style.Flex.JustifyContent);
        if (alignment.Position is not (CssValueKeyword.Left or CssValueKeyword.Right))
        {
            return alignment;
        }

        var isLeft = alignment.Position is CssValueKeyword.Left;
        bool isStart;
        if (!IsColumn)
        {
            isStart = isLeft != _direction.IsRightToLeft;
        }
        else if (_direction.IsHorizontal)
        {
            // The items follow each other from the top to the bottom, so none of the two sides
            // makes sense.
            isStart = true;
        }
        else
        {
            isStart = isLeft != _direction.HasReversedBlocks;
        }

        var position = isStart
            ? CssValueKeyword.Start
            : CssValueKeyword.End;
        return new BoxAlignment(position, alignment.Overflow);
    }

    // Where an item is across the line. The result is one of the words "stretch", "flow-start",
    // "flow-end", "center", "baseline" and "last".
    public CssValueKeyword ResolveAlignSelf(ComputedStyle item, bool isAbsolute = false)
    {
        // If a margin uses the free space, nothing is left for the alignment.
        var edge = item.Edge;
        var hasAutoMargin = IsHorizontal
            ? edge.MarginTop.IsAuto || edge.MarginBottom.IsAuto
            : edge.MarginLeft.IsAuto || edge.MarginRight.IsAuto;
        if (hasAutoMargin && !isAbsolute)
        {
            return CssValueKeyword.FlowStart;
        }

        if (IsWebkitBox)
        {
            return _style.Flex.WebkitBoxAlign switch
            {
                CssValueKeyword.Baseline => CssValueKeyword.Baseline,
                CssValueKeyword.Center => CssValueKeyword.Center,
                CssValueKeyword.Stretch => CssValueKeyword.Stretch,
                CssValueKeyword.Start => CssValueKeyword.FlowStart,
                CssValueKeyword.End => CssValueKeyword.FlowEnd,
                _ => throw new InvalidOperationException("The value of the property \"-webkit-box-align\" is not defined."),
            };
        }

        var position = item.ResolveAlignSelf(_style, CssValueKeyword.Stretch).Position;
        switch (position)
        {
            case CssValueKeyword.Start:
                return CssValueKeyword.FlowStart;
            case CssValueKeyword.End:
                return CssValueKeyword.FlowEnd;
            case CssValueKeyword.SelfStart:
                return FindOwnEdge(item, true);
            case CssValueKeyword.SelfEnd:
                return FindOwnEdge(item, false);
            case CssValueKeyword.FlowStart when IsWrapReversed:
                return CssValueKeyword.FlowEnd;
            case CssValueKeyword.FlowEnd when IsWrapReversed:
                return CssValueKeyword.FlowStart;
            default:
                return position;
        }
    }

    // Whether an item that is larger than its line starts at the start of the line in any case.
    public bool IsSafe(ComputedStyle item)
    {
        return !IsWebkitBox && item.ResolveAlignSelf(_style, CssValueKeyword.Stretch).Overflow is CssValueKeyword.Safe;
    }

    private static bool HasWord(CssValue value, CssValueKeyword keyword)
    {
        if (value is not CssListValue list)
        {
            return value is CssKeywordValue word && word.Keyword == keyword;
        }

        foreach (var item in list.Values)
        {
            if (HasWord(item, keyword))
            {
                return true;
            }
        }

        return false;
    }

    // The words "self-start" and "self-end" relate to the direction of the item itself.
    private CssValueKeyword FindOwnEdge(ComputedStyle item, bool isStart)
    {
        var ownSides = LogicalSides.InlineStart | LogicalSides.BlockStart;
        var sides = item.Direction.ToLogical(ownSides, _direction);
        var crossStart = IsColumn
            ? LogicalSides.InlineStart
            : LogicalSides.BlockStart;
        var isSameStart = sides.HasFlag(crossStart);
        return isSameStart == isStart
            ? CssValueKeyword.FlowStart
            : CssValueKeyword.FlowEnd;
    }
}
