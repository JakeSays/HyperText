// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css.Selectors;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Styles;
using HyperText.Painting.Backgrounds;
using HyperText.Painting.Boxes;
using HyperText.Painting.Display;
using HyperText.Painting.Geometry;
using HyperText.Style;
using HyperText.Style.Selectors;

namespace HyperText.Painting.Scrolling;

// Draws the scroll bars of a box and the corner between them, in the look of Chrome or in that of the page.
internal sealed class ScrollbarPainter
{
    // The sizes of the theme in CSS pixels
    private const float ThumbThickness = 9;

    // How much of the thumb is visible while nobody uses a scroll bar on top of the content.
    private const float ThinShare = 0.4f;

    private readonly DisplayListBuilder _list;
    private readonly BoxPainter _boxes;

    public ScrollbarPainter(DisplayListBuilder list, BoxPainter boxes)
    {
        _list = list;
        _boxes = boxes;
    }

    // Whether the box has scroll bars or a resizer above its content. If the scroll bars are missing, a resizer always covers a part of the content.
    public static bool AreOnTop(BoxFragment box)
    {
        return box.Scrollbars is Scrollbars.None
            ? ScrollCorner.HasResizer(box)
            : ScrollbarRules.IsOverlay((LayoutBox)box.Node);
    }

    public void Draw(BoxFragment box, PhysicalOffset offset)
    {
        var hasResizer = ScrollCorner.HasResizer(box);
        if (box.Scrollbars is Scrollbars.None && !hasResizer)
        {
            return;
        }

        // The scroll bars of a very small box are larger than the box.
        _list.Save();
        _list.Clip(PaintRect.Snap(new PhysicalRect(offset, box.Size)), false);
        DrawBar(ScrollbarPlaces.Create(box, offset, true));
        DrawBar(ScrollbarPlaces.Create(box, offset, false));
        var corner = ScrollCorner.FindPlace(box, offset);
        if (ScrollCorner.IsFree(box))
        {
            DrawCorner((LayoutBox)box.Node, corner);
        }

        if (hasResizer)
        {
            DrawResizer(box, corner);
        }

        _list.Restore();
    }

    private void DrawBar(ScrollbarPlaces? places)
    {
        if (places is null)
        {
            return;
        }

        if (ScrollbarRules.HasCustomLook(places.Box))
        {
            DrawCustomBar(places);
        }
        else if (ScrollbarRules.IsOverlay(places.Box))
        {
            DrawBarOnTop(places);
        }
        else
        {
            DrawUsualBar(places);
        }
    }

    private void DrawUsualBar(ScrollbarPlaces places)
    {
        var colors = new ScrollbarColors(ScrollbarRules.FindOwner(places.Box).Style);
        DrawButton(places, ScrollbarPart.StartBackButton, places.StartBackButton, colors);
        DrawButton(places, ScrollbarPart.EndForwardButton, places.EndForwardButton, colors);
        if (places.Track.IsEmpty)
        {
            return;
        }

        _list.Fill(places.Track, colors.Track);
        if (!places.Thumb.IsEmpty)
        {
            DrawThumb(FindThumb(places), FindColor(places, ScrollbarPart.Thumb, colors));
        }
    }

    // The scroll bar is only a thin line until the mouse points at it.
    private void DrawBarOnTop(ScrollbarPlaces places)
    {
        var colors = new ScrollbarColors(ScrollbarRules.FindOwner(places.Box).Style);
        var thumb = FindThumb(places);
        if (places.State.HoveredPart is not ScrollbarPart.None || places.State.PressedPart is not ScrollbarPart.None)
        {
            _list.Fill(places.Bar, colors.Track);
            DrawThumb(thumb, FindColor(places, ScrollbarPart.Thumb, colors));
            return;
        }

        if (places.State.IsHorizontal)
        {
            thumb = new PaintRect(thumb.Left, MathF.Floor(thumb.Bottom - (thumb.Height * ThinShare)), thumb.Right, thumb.Bottom);
        }
        else
        {
            var width = MathF.Ceiling(thumb.Width * ThinShare);
            thumb = ScrollbarRules.IsVerticalLeft(places.Box.Style)
                ? new PaintRect(thumb.Left, thumb.Top, thumb.Left + width, thumb.Bottom)
                : new PaintRect(thumb.Right - width, thumb.Top, thumb.Right, thumb.Bottom);
        }

        DrawThumb(thumb, colors.ThinThumb);
    }

    private void DrawThumb(PaintRect rect, PaintColor color)
    {
        const float Half = 0.5f;
        _list.Fill(new RoundedRect(rect, new CornerRadii(MathF.Min(rect.Width, rect.Height) * Half)), color);
    }

    // The visible part of the thumb. It has the same distance from both sides.
    private static PaintRect FindThumb(ScrollbarPlaces places)
    {
        var thickness = ScrollbarRules.Round(ScrollbarRules.FindScaledSize(places.Box, ThumbThickness));
        thickness -= (places.Thickness - thickness) % 2;
        var distance = (places.Thickness - thickness) / 2;
        var thumb = places.Thumb;
        return places.State.IsHorizontal
            ? PaintRect.FromSize(thumb.Left, thumb.Top + distance, thumb.Width, thickness)
            : PaintRect.FromSize(thumb.Left + distance, thumb.Top, thickness, thumb.Height);
    }

    private static PaintColor FindColor(ScrollbarPlaces places, ScrollbarPart part, ScrollbarColors colors)
    {
        var state = places.State;
        var isActive = state.IsEnabled && (state.PressedPart == part || state.HoveredPart == part);
        return isActive && !IsAtEnd(places, part)
            ? colors.HoveredThumb
            : colors.Thumb;
    }

    // Whether a button does not have an effect, because there is no more content in its direction.
    private static bool IsAtEnd(ScrollbarPlaces places, ScrollbarPart part)
    {
        return part switch
        {
            ScrollbarPart.StartBackButton => places.ThumbOffset == 0,
            ScrollbarPart.EndForwardButton => places.ThumbOffset == places.ThumbWay,
            ScrollbarPart.None or
            ScrollbarPart.Bar or
            ScrollbarPart.StartForwardButton or
            ScrollbarPart.Track or
            ScrollbarPart.BackTrack or
            ScrollbarPart.Thumb or
            ScrollbarPart.ForwardTrack or
            ScrollbarPart.EndBackButton => false,
            _ => throw new ArgumentOutOfRangeException(nameof(part), part, "The part is not defined."),
        };
    }

    private void DrawButton(ScrollbarPlaces places, ScrollbarPart part, PaintRect button, ScrollbarColors colors)
    {
        if (!button.IsEmpty)
        {
            var isBack = part is ScrollbarPart.StartBackButton;
            var isPressed = places.State.PressedPart == part && !IsAtEnd(places, part);
            ArrowButtonPainter.Draw(_list, button, places.State.IsHorizontal, isBack, isPressed, colors.Track, FindColor(places, part, colors));
        }
    }

    private void DrawCustomBar(ScrollbarPlaces places)
    {
        DrawPart(places, ScrollbarPart.Bar, places.Bar);
        DrawPart(places, ScrollbarPart.StartBackButton, places.StartBackButton);
        DrawPart(places, ScrollbarPart.EndBackButton, places.EndBackButton);
        DrawPart(places, ScrollbarPart.StartForwardButton, places.StartForwardButton);
        DrawPart(places, ScrollbarPart.EndForwardButton, places.EndForwardButton);
        DrawPart(places, ScrollbarPart.Track, places.Track);
        if (places.HasThumb)
        {
            DrawPart(places, ScrollbarPart.BackTrack, places.BackTrack);
            DrawPart(places, ScrollbarPart.ForwardTrack, places.ForwardTrack);
            DrawPart(places, ScrollbarPart.Thumb, places.Thumb);
        }
    }

    private void DrawPart(ScrollbarPlaces places, ScrollbarPart part, PaintRect rect)
    {
        if (!rect.IsEmpty && places.FindStyle(part) is { } style)
        {
            DrawBox(style, rect);
        }
    }

    // A part with a style of its own is like an empty box with this size.
    private void DrawBox(ComputedStyle style, PaintRect rect)
    {
        _boxes.Draw(style, new BackgroundArea(rect.ToPhysicalRect(), style.Borders, default));
    }

    private void DrawCorner(LayoutBox box, PaintRect rect)
    {
        if (ScrollbarRules.HasCustomLook(box))
        {
            if (ScrollbarRules.FindPartStyle(box, CssPseudoElement.ScrollbarCorner) is { Box.Display.IsNone: false } style)
            {
                DrawBox(style, rect);
            }
            else
            {
                _list.Fill(rect, PaintColor.White);
            }
        }
        else if (!ScrollbarRules.IsOverlay(box))
        {
            _list.Fill(rect, new ScrollbarColors(ScrollbarRules.FindOwner(box).Style).Track);
        }
    }

    private void DrawResizer(BoxFragment box, PaintRect rect)
    {
        var node = (LayoutBox)box.Node;
        if (ScrollbarRules.FindPartStyle(node, CssPseudoElement.Resizer) is { Box.Display.IsNone: false } style)
        {
            DrawBox(style, rect);
        }
        else
        {
            ResizerPainter.Draw(_list, rect, node.Tree.ScreenScale, ScrollbarRules.IsVerticalLeft(box.Style));
        }
    }
}
