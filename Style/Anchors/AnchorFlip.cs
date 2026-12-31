// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Values;

namespace HyperText.Style.Anchors;

// Changes the value of a property for another version of the position. If "left" becomes "right",
// for example, the same happens to the side of the anchor.
internal readonly struct AnchorFlip
{
    private const double FullPercentage = 100;

    private readonly PositionFlip _flip;

    // The direction of the container of the box
    private readonly CssWritingDirection _direction;

    // Whether the property belongs to the direction along the lines.
    private readonly bool _isInline;

    private readonly CssPropertyId _property;

    private bool IsMirrored => _isInline
        ? _flip.IsInlineMirrored
        : _flip.IsBlockMirrored;

    // The value comes from this property.
    public AnchorFlip(PositionFlip flip, CssPropertyId property, CssWritingDirection direction)
    {
        _flip = flip;
        _property = property;
        _direction = direction;
        _isInline = IsHorizontal(property) == direction.IsHorizontal;
    }

    public CssValue Flip(CssValue value)
    {
        return _property switch
        {
            CssPropertyId.AlignSelf or CssPropertyId.JustifySelf => FlipAlignment(value),
            CssPropertyId.PositionArea when PositionArea.IsArea(value) => FlipArea(value),

            // The sides in functions become others when the value is computed.
            _ => value,
        };
    }

    // The word for a side of an anchor, or for one of its sizes
    public CssValueKeyword FlipSide(CssValueKeyword side)
    {
        switch (side)
        {
            case CssValueKeyword.Top:
                return FlipPhysicalSide(CssLogicalSide.Top);
            case CssValueKeyword.Right:
                return FlipPhysicalSide(CssLogicalSide.Right);
            case CssValueKeyword.Bottom:
                return FlipPhysicalSide(CssLogicalSide.Bottom);
            case CssValueKeyword.Left:
                return FlipPhysicalSide(CssLogicalSide.Left);
            case CssValueKeyword.Start:
            case CssValueKeyword.End:
            case CssValueKeyword.SelfStart:
            case CssValueKeyword.SelfEnd:
                return IsMirrored
                    ? FindOpposite(side)
                    : side;
            case CssValueKeyword.Center:
            case CssValueKeyword.Inside:
            case CssValueKeyword.Outside:
                return side;
            case CssValueKeyword.Width:
            case CssValueKeyword.Height:
            case CssValueKeyword.Block:
            case CssValueKeyword.Inline:
            case CssValueKeyword.SelfBlock:
            case CssValueKeyword.SelfInline:
                return _flip.IsTurned
                    ? FindOtherSize(side)
                    : side;
            default:
                throw new ArgumentOutOfRangeException(nameof(side), side, "The word is not the side of an anchor.");
        }
    }

    public double FlipPercentage(double percentage)
    {
        return IsMirrored
            ? FullPercentage - percentage
            : percentage;
    }

    private static bool IsHorizontal(CssPropertyId property)
    {
        return property is
            CssPropertyId.Left or
            CssPropertyId.Right or
            CssPropertyId.MarginLeft or
            CssPropertyId.MarginRight or
            CssPropertyId.JustifySelf or
            CssPropertyId.Width or
            CssPropertyId.MinWidth or
            CssPropertyId.MaxWidth;
    }

    private static CssValueKeyword FindOtherSize(CssValueKeyword size)
    {
        return size switch
        {
            CssValueKeyword.Width => CssValueKeyword.Height,
            CssValueKeyword.Height => CssValueKeyword.Width,
            CssValueKeyword.Block => CssValueKeyword.Inline,
            CssValueKeyword.Inline => CssValueKeyword.Block,
            CssValueKeyword.SelfBlock => CssValueKeyword.SelfInline,
            CssValueKeyword.SelfInline => CssValueKeyword.SelfBlock,
            _ => throw new ArgumentOutOfRangeException(nameof(size), size, "The word is not a size."),
        };
    }

    // The word for the other side, or the same word if it does not belong to a side
    private static CssValueKeyword FindOpposite(CssValueKeyword side)
    {
        return side switch
        {
            CssValueKeyword.Left => CssValueKeyword.Right,
            CssValueKeyword.Right => CssValueKeyword.Left,
            CssValueKeyword.Start => CssValueKeyword.End,
            CssValueKeyword.End => CssValueKeyword.Start,
            CssValueKeyword.SelfStart => CssValueKeyword.SelfEnd,
            CssValueKeyword.SelfEnd => CssValueKeyword.SelfStart,
            CssValueKeyword.FlexStart => CssValueKeyword.FlexEnd,
            CssValueKeyword.FlexEnd => CssValueKeyword.FlexStart,
            _ => side,
        };
    }

    private CssValueKeyword FlipPhysicalSide(CssLogicalSide side)
    {
        return AreaWord.FindPhysicalSource(_flip, _direction, side) switch
        {
            CssLogicalSide.Top => CssValueKeyword.Top,
            CssLogicalSide.Right => CssValueKeyword.Right,
            CssLogicalSide.Bottom => CssValueKeyword.Bottom,
            CssLogicalSide.Left => CssValueKeyword.Left,
            _ => throw new InvalidOperationException("The side is not one of the screen."),
        };
    }

    private CssValue FlipAlignment(CssValue value)
    {
        return value switch
        {
            CssKeywordValue word => CssKeywordValue.Create(FlipAlignment(word.Keyword)),
            CssPairValue { Second: CssKeywordValue word } pair => new CssPairValue(pair.First, CssKeywordValue.Create(FlipAlignment(word.Keyword))),
            _ => value,
        };
    }

    private CssValueKeyword FlipAlignment(CssValueKeyword position)
    {
        var result = IsMirrored
            ? FindOpposite(position)
            : position;
        if (!_flip.IsTurned || result is not (CssValueKeyword.Left or CssValueKeyword.Right))
        {
            return result;
        }

        // Only "justify-self" supports these words, and the value now is that of "align-self".
        return result is CssValueKeyword.Left == _direction.IsRightToLeft
            ? CssValueKeyword.SelfEnd
            : CssValueKeyword.SelfStart;
    }

    private CssValue FlipArea(CssValue value)
    {
        PositionArea.Split(value, out var first, out var second);
        var firstWord = AreaWord.Find(first);
        var secondWord = AreaWord.Find(second);

        // If both words lack a direction, the first one is for that across the lines.
        var isFirstHorizontal = firstWord?.IsHorizontal(_direction, _direction)
            ?? !secondWord?.IsHorizontal(_direction, _direction)
            ?? !_direction.IsHorizontal;
        var isFirstInline = isFirstHorizontal == _direction.IsHorizontal;
        var newFirst = firstWord?.Flip(_flip, _direction, isFirstInline) ?? first;
        var newSecond = secondWord?.Flip(_flip, _direction, !isFirstInline) ?? second;
        return _flip.IsTurned
            ? PositionArea.CreateValue(newSecond, newFirst)
            : PositionArea.CreateValue(newFirst, newSecond);
    }
}
