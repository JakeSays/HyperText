// Copyright 2012 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using HyperText.Css;
using HyperText.Css.Selectors;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Selectors;
using HyperText.Style.Values;

namespace HyperText.Layout.Scrolling;

// One scroll bar of a box with the places of its parts, in whole pixels of the screen
internal sealed class ScrollbarPlaces
{
    // The length of a button of the theme in CSS pixels
    private const float ButtonLength = 18;

    private readonly int _start;
    private readonly int _length;
    private readonly int _side;

    // The length of the visible content, which includes a gutter that is not in use
    private readonly int _visibleLength;

    // The place of the thumb that belongs to the first scroll position
    private int _thumbStart;

    public LayoutBox Box { get; }

    // The place of the box in the coordinates of the scroll bar
    public PhysicalOffset Offset { get; }

    public ScrollState Scroll { get; }

    public ScrollbarState State { get; }

    // The width of a vertical scroll bar, or the height of a horizontal one
    public int Thickness { get; }

    public PaintRect Bar => CreateRect(_start, _length);

    public PaintRect StartBackButton { get; private set; }

    // This button and the next one only exist if a style sheet displays them.
    public PaintRect StartForwardButton { get; private set; }

    public PaintRect EndBackButton { get; private set; }

    public PaintRect EndForwardButton { get; private set; }

    public PaintRect Track { get; private set; }

    public PaintRect BackTrack { get; private set; }

    public PaintRect ForwardTrack { get; private set; }

    // The part that moves, with the full width of the scroll bar. It is empty if the user cannot
    // scroll.
    public PaintRect Thumb { get; private set; }

    public int ThumbLength { get; private set; }

    // The distance of the thumb from its first place
    public int ThumbOffset { get; private set; }

    // How far the thumb can move
    public int ThumbWay { get; private set; }

    // Whether there is enough room for the thumb.
    public bool HasThumb => ThumbWay >= 0;

    private ScrollbarPlaces(BoxFragment fragment, PhysicalOffset offset, bool isHorizontal, ScrollState scroll)
    {
        Box = (LayoutBox)fragment.Node;
        Offset = offset;
        Scroll = scroll;
        Thickness = ScrollbarRules.FindThickness(Box, isHorizontal);
        var hasCorner = ScrollCorner.IsFree(fragment);
        var corner = hasCorner
            ? ScrollCorner.FindPlace(fragment, offset)
            : default;
        var rect = PaintRect.Snap(new PhysicalRect(offset, fragment.Size));
        var borders = fragment.Borders;
        var isVerticalLeft = ScrollbarRules.IsVerticalLeft(fragment.Style);
        if (isHorizontal)
        {
            _start = (int)rect.Left + borders.Left.ToInteger();
            _visibleLength = (int)rect.Width - borders.HorizontalSum.ToInteger();
            _length = _visibleLength - (int)corner.Width;
            _side = (int)rect.Bottom - borders.Bottom.ToInteger() - Thickness;
            if (isVerticalLeft)
            {
                _start += (int)corner.Width;
            }
        }
        else
        {
            _start = (int)rect.Top + borders.Top.ToInteger();
            _visibleLength = (int)rect.Height - borders.VerticalSum.ToInteger();
            _length = _visibleLength - (int)corner.Height;
            _side = isVerticalLeft
                ? (int)rect.Left + borders.Left.ToInteger()
                : (int)rect.Right - borders.Right.ToInteger() - Thickness;
        }

        _length = int.Max(_length, 0);
        if (fragment.Scrollbars is Scrollbars.Both && !ScrollbarRules.IsOverlay(Box))
        {
            _visibleLength -= ScrollbarRules.FindThickness(Box, !isHorizontal);
        }

        _visibleLength = int.Max(_visibleLength, 0);
        var canMove = isHorizontal
            ? scroll.CanMoveHorizontally
            : scroll.CanMoveVertically;
        var overflow = isHorizontal
            ? fragment.Style.Box.OverflowX
            : fragment.Style.Box.OverflowY;
        var pointer = Box.Tree.ScrollbarPointer is { } current && current.IsHorizontal == isHorizontal && current.Target.Equals(new ScrollTarget(Box))
            ? current
            : null;
        State = new ScrollbarState(
            isHorizontal,
            canMove || overflow is not CssValueKeyword.Scroll,
            hasCorner,
            pointer?.HoveredPart ?? ScrollbarPart.None,
            pointer?.PressedPart ?? ScrollbarPart.None);
    }

    // The result is null if the box does not have this scroll bar.
    public static ScrollbarPlaces? Create(BoxFragment box, PhysicalOffset offset, bool isHorizontal)
    {
        var scrollbar = isHorizontal
            ? Scrollbars.Horizontal
            : Scrollbars.Vertical;
        if (!box.Scrollbars.HasFlag(scrollbar) || box.Scroll is not { } scroll)
        {
            return null;
        }

        var result = new ScrollbarPlaces(box, offset, isHorizontal, scroll);
        if (ScrollbarRules.HasCustomLook(result.Box))
        {
            result.PlaceCustomParts();
        }
        else
        {
            result.PlaceUsualParts();
        }

        return result;
    }

    // What a style sheet calls a part
    public static CssPseudoElement FindPseudoElement(ScrollbarPart part)
    {
        return part switch
        {
            ScrollbarPart.Bar => CssPseudoElement.Scrollbar,
            ScrollbarPart.StartBackButton or ScrollbarPart.StartForwardButton or ScrollbarPart.EndBackButton or ScrollbarPart.EndForwardButton =>
                CssPseudoElement.ScrollbarButton,
            ScrollbarPart.Track => CssPseudoElement.ScrollbarTrack,
            ScrollbarPart.BackTrack or ScrollbarPart.ForwardTrack => CssPseudoElement.ScrollbarTrackPiece,
            ScrollbarPart.Thumb => CssPseudoElement.ScrollbarThumb,
            _ => throw new ArgumentOutOfRangeException(nameof(part), part, "The part does not have a style."),
        };
    }

    // The visible part of the thumb in the look of the theme. It has the same distance from both
    // sides. While nobody uses a scroll bar on top of the content, it is only a thin line.
    public PaintRect FindVisibleThumb(bool isThin)
    {
        // How much of the thumb belongs to this line
        const float ThinShare = 0.4f;
        const float ThumbThickness = 9;
        var thickness = ScrollbarRules.Round(ScrollbarRules.FindScaledSize(Box, ThumbThickness));
        thickness -= (Thickness - thickness) % 2;
        var distance = (Thickness - thickness) / 2;
        if (State.IsHorizontal)
        {
            var row = PaintRect.FromSize(Thumb.Left, Thumb.Top + distance, Thumb.Width, thickness);
            return isThin
                ? new PaintRect(row.Left, MathF.Floor(row.Bottom - (row.Height * ThinShare)), row.Right, row.Bottom)
                : row;
        }

        var column = PaintRect.FromSize(Thumb.Left + distance, Thumb.Top, thickness, Thumb.Height);
        if (!isThin)
        {
            return column;
        }

        var width = MathF.Ceiling(column.Width * ThinShare);
        return ScrollbarRules.IsVerticalLeft(Box.Style)
            ? new PaintRect(column.Left, column.Top, column.Left + width, column.Bottom)
            : new PaintRect(column.Right - width, column.Top, column.Right, column.Bottom);
    }

    // The part at a point
    public ScrollbarPart FindPart(Vector2 point)
    {
        if (!Bar.Contains(point))
        {
            return ScrollbarPart.None;
        }

        if (Track.Contains(point))
        {
            if (Thumb.Contains(point))
            {
                return ScrollbarPart.Thumb;
            }

            if (BackTrack.Contains(point))
            {
                return ScrollbarPart.BackTrack;
            }

            return ForwardTrack.Contains(point)
                ? ScrollbarPart.ForwardTrack
                : ScrollbarPart.Track;
        }

        if (StartBackButton.Contains(point))
        {
            return ScrollbarPart.StartBackButton;
        }

        if (EndForwardButton.Contains(point))
        {
            return ScrollbarPart.EndForwardButton;
        }

        if (EndBackButton.Contains(point))
        {
            return ScrollbarPart.EndBackButton;
        }

        return StartForwardButton.Contains(point)
            ? ScrollbarPart.StartForwardButton
            : ScrollbarPart.Bar;
    }

    // The coordinate of a point along the scroll bar
    public float FindCoordinate(Vector2 point)
    {
        return State.IsHorizontal
            ? point.X
            : point.Y;
    }

    // Whether the thumb is at a coordinate.
    public bool IsThumbAt(float coordinate)
    {
        var start = _thumbStart + ThumbOffset;
        return coordinate >= start && coordinate < start + ThumbLength;
    }

    // The place of the thumb with its middle at a coordinate
    public int FindThumbOffset(float coordinate)
    {
        return int.Clamp((int)coordinate - _thumbStart - (ThumbLength / 2), 0, int.Max(ThumbWay, 0));
    }

    // The scroll position that belongs to another place of the thumb
    public PhysicalOffset FindPosition(int thumbOffset)
    {
        var isHorizontal = State.IsHorizontal;
        var minimum = FindLength(Scroll.Minimum, isHorizontal);
        var distance = FindLength(Scroll.Maximum, isHorizontal) - minimum;
        var position = ThumbWay > 0
            ? LayoutUnit.Round((float)int.Clamp(thumbOffset, 0, ThumbWay) * distance / ThumbWay) + LayoutUnit.FromPixels(minimum)
            : LayoutUnit.FromPixels(minimum);
        return isHorizontal
            ? new PhysicalOffset(position, Scroll.Position.Top)
            : new PhysicalOffset(Scroll.Position.Left, position);
    }

    // The style of a part with another look, or null if the page does not define one
    public ComputedStyle? FindStyle(ScrollbarPart part)
    {
        if (ScrollbarRules.FindPartStyle(Box, FindPseudoElement(part), State, part) is not { Box.Display.IsNone: false } style)
        {
            return null;
        }

        // The usual scroll bars do not have these two buttons, so they only exist if the style
        // sheet displays them.
        return part is ScrollbarPart.StartForwardButton or ScrollbarPart.EndBackButton && style.Box.Display != StyleDisplay.Block
            ? null
            : style;
    }

    private static int FindLength(PhysicalOffset offset, bool isHorizontal)
    {
        return isHorizontal
            ? offset.Left.ToNearestInteger()
            : offset.Top.ToNearestInteger();
    }

    private PaintRect CreateRect(int start, int length)
    {
        return State.IsHorizontal
            ? PaintRect.FromSize(start, _side, length, Thickness)
            : PaintRect.FromSize(_side, start, Thickness, length);
    }

    private void PlaceUsualParts()
    {
        var buttonLength = ScrollbarRules.IsOverlay(Box)
            ? 0
            : int.Min(ScrollbarRules.Round(ScrollbarRules.FindScaledSize(Box, ButtonLength)), _length / 2);
        StartBackButton = CreateRect(_start, buttonLength);
        EndForwardButton = CreateRect(_start + _length - buttonLength, buttonLength);
        var trackLength = _length - (2 * buttonLength);
        Track = CreateRect(_start + buttonLength, trackLength);
        SplitTrack(_start + buttonLength, trackLength, ScrollbarRules.FindThumbLength(Box));
    }

    private void PlaceCustomParts()
    {
        var startBackLength = FindLength(ScrollbarPart.StartBackButton);
        var startForwardLength = FindLength(ScrollbarPart.StartForwardButton);
        var endBackLength = FindLength(ScrollbarPart.EndBackButton);
        var endForwardLength = FindLength(ScrollbarPart.EndForwardButton);
        var trackStart = _start;
        var trackLength = _length;
        if (startBackLength + startForwardLength + endBackLength + endForwardLength <= _length)
        {
            var end = _start + _length;
            StartBackButton = CreateRect(_start, startBackLength);
            StartForwardButton = CreateRect(_start + startBackLength, startForwardLength);
            EndForwardButton = CreateRect(end - endForwardLength, endForwardLength);
            EndBackButton = CreateRect(end - endForwardLength - endBackLength, endBackLength);
            FindMargins(ScrollbarPart.Track, out var startMargin, out var endMargin);
            trackStart += startBackLength + startForwardLength + startMargin;
            trackLength = end - endForwardLength - endBackLength - endMargin - trackStart;
        }

        Track = CreateRect(trackStart, trackLength);
        FindMargins(ScrollbarPart.BackTrack, out var backMargin, out _);
        FindMargins(ScrollbarPart.ForwardTrack, out _, out var forwardMargin);
        SplitTrack(trackStart + backMargin, trackLength - backMargin - forwardMargin, FindLength(ScrollbarPart.Thumb));
    }

    // The length of a button, or the smallest one of the thumb
    private int FindLength(ScrollbarPart part)
    {
        if (FindStyle(part) is not { } style)
        {
            return 0;
        }

        var usualSize = part is ScrollbarPart.Thumb
            ? ScrollbarRules.FindThumbLength(Box)
            : ScrollbarRules.FindThemeThickness(Box);
        return ScrollbarRules.FindPartSize(style, State.IsHorizontal, _length, usualSize);
    }

    private void FindMargins(ScrollbarPart part, out int start, out int end)
    {
        start = 0;
        end = 0;
        if (FindStyle(part) is not { } style)
        {
            return;
        }

        var (startMargin, endMargin) = State.IsHorizontal
            ? (style.Edge.MarginLeft, style.Edge.MarginRight)
            : (style.Edge.MarginTop, style.Edge.MarginBottom);
        start = FindMargin(startMargin);
        end = FindMargin(endMargin);

        // Percentages do not have an effect.
        static int FindMargin(StyleLength margin)
        {
            return margin.IsKeyword
                ? 0
                : margin.ToLayoutUnit(LayoutUnit.Zero).ToNearestInteger();
        }
    }

    private void SplitTrack(int start, int length, int smallestThumbLength)
    {
        var isHorizontal = State.IsHorizontal;
        var minimum = FindLength(Scroll.Minimum, isHorizontal);
        var distance = FindLength(Scroll.Maximum, isHorizontal) - minimum;
        var totalLength = _visibleLength + distance;
        _thumbStart = start;
        if (State.IsEnabled)
        {
            var share = totalLength > 0
                ? (float)_visibleLength / totalLength
                : 0;
            ThumbLength = int.Min(int.Max(ScrollbarRules.Round(share * length), smallestThumbLength), length);
        }

        ThumbWay = length - ThumbLength;
        if (State.IsEnabled && distance > 0)
        {
            ThumbOffset = (int)((float)(FindLength(Scroll.Position, isHorizontal) - minimum) / distance * ThumbWay);
        }

        Thumb = CreateRect(start + ThumbOffset, ThumbLength);
        var backLength = ThumbOffset + (ThumbLength / 2);
        BackTrack = CreateRect(start, backLength);
        ForwardTrack = CreateRect(start + backLength, length - backLength);
    }
}
