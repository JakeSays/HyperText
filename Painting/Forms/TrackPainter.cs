// Copyright 2012 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using HyperText.Css;
using HyperText.Dom.Elements;
using HyperText.Layout.Boxes;
using HyperText.Layout.Forms;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Painting.Display;
using HyperText.Painting.Geometry;
using HyperText.Style;

namespace HyperText.Painting.Forms;

// Draws sliders and progress bars as the theme of Chromium does.
internal sealed class TrackPainter
{
    private const float TrackThickness = 8;
    private const float ThumbThickness = 16;
    private const float TrackRadius = 40;

    private readonly DisplayListBuilder _list;

    public TrackPainter(DisplayListBuilder list)
    {
        _list = list;
    }

    // The rectangle consists of whole pixels, in contrast to the offset, which is the place of the field on the page.
    public void DrawSlider(BoxFragment box, PaintRect rect, PhysicalOffset offset)
    {
        DrawMarks(box, rect, offset);
        var style = box.Style;
        var isHorizontal = style.Direction.IsHorizontal;
        var isReversed = style.Direction.HasReversedLines;
        var colors = ControlColorFinder.FindForAccent(box, true);
        var thickness = TrackThickness * style.EffectiveZoom;
        var track = AlignTrack(rect, isHorizontal, isReversed, thickness);

        // The button covers the ends of the track completely.
        track = isHorizontal
            ? new PaintRect(track.Left + 1, track.Top, track.Right - 1, track.Bottom)
            : new PaintRect(track.Left, track.Top + 1, track.Right, track.Bottom - 1);
        var shape = ControlPainter.Round(track, TrackRadius);
        _list.Fill(shape, colors.Fill);

        // If the button is missing, the value starts at the start.
        var thumb = FindPart(box, PartNames.SliderThumb, default)?.Offset ?? default;
        var end = isHorizontal
            ? rect.Left + MathF.Round(thumb.Left.ToSingle(), MidpointRounding.AwayFromZero)
            : rect.Top + MathF.Round(thumb.Top.ToSingle(), MidpointRounding.AwayFromZero);
        _list.Save();
        _list.Clip(new RoundedRect(AlignTrack(rect, isHorizontal, isReversed, thickness, end)));
        _list.Fill(shape, ControlColorFinder.FindAccent(box, colors, colors.SliderAccent));
        _list.Restore();
        DrawTrackBorder(track, style, colors);
    }

    public void DrawThumb(BoxFragment box, PaintRect rect)
    {
        const float Inset = 0.5f;
        var radius = MathF.Max(rect.Width, rect.Height) / 2;
        var colors = ControlColorFinder.FindForAccent(box, true);
        _list.Fill(ControlPainter.Round(rect.Expand(-Inset), radius), ControlColorFinder.FindAccent(box, colors, colors.SliderAccent));
    }

    public void DrawProgress(BoxFragment box, PaintRect rect)
    {
        // The length of the moving part if the end is not known
        const float ActivityBlockCount = 5;
        const float SmallestLength = 2;
        if (rect.IsEmpty)
        {
            return;
        }

        var style = box.Style;
        var isHorizontal = style.Direction.IsHorizontal;
        var colors = ControlColorFinder.FindForAccent(box, true);
        var controlThickness = isHorizontal
            ? rect.Height
            : rect.Width;
        var thickness = controlThickness * TrackThickness / ThumbThickness;
        var track = AlignTrack(rect, isHorizontal, false, thickness);
        var shape = ControlPainter.Round(track, TrackRadius);
        _list.Save();
        if (style.Direction.HasReversedLines)
        {
            var center = new Vector3(rect.Center, 0);
            var mirror = isHorizontal
                ? Matrix4x4.CreateScale(-1, 1, 1, center)
                : Matrix4x4.CreateScale(1, -1, 1, center);
            _list.Transform(mirror);
        }

        _list.Fill(shape, colors.Fill);
        var position = box.Node.Source is ProgressElement progress
            ? progress.Position
            : 0;
        var isKnown = position >= 0;
        var fullLength = isHorizontal
            ? rect.Width
            : rect.Height;
        var length = isKnown
            ? MathF.Truncate((float)(fullLength * position))
            : MathF.Truncate(fullLength / ActivityBlockCount);
        if (length > 0)
        {
            length = MathF.Max(length, SmallestLength);
        }

        var valueRect = isHorizontal
            ? PaintRect.FromSize(rect.Left, rect.Top, length, rect.Height)
            : PaintRect.FromSize(rect.Left, rect.Top, rect.Width, length);
        var value = AlignTrack(valueRect, isHorizontal, false, thickness);
        var accent = ControlColorFinder.FindAccent(box, colors, colors.Accent);
        if (isKnown)
        {
            _list.Save();
            _list.Clip(shape);
            _list.Fill(value, accent);
            _list.Restore();
        }
        else
        {
            _list.Fill(ControlPainter.Round(value, TrackRadius), accent);
        }

        DrawTrackBorder(track, style, colors);
        _list.Restore();
    }

    // The part of a slider or bar around its center line. The end is the place of the value, or null for the whole bar.
    private static PaintRect AlignTrack(PaintRect rect, bool isHorizontal, bool isReversed, float thickness, float? end = null)
    {
        var half = thickness / 2;
        var center = rect.Center;
        if (isHorizontal)
        {
            var left = end is { } leftEnd && isReversed
                ? leftEnd + half
                : rect.Left;
            var right = end is { } rightEnd && !isReversed
                ? rightEnd + half
                : rect.Right;
            return new PaintRect(left, MathF.Max(rect.Top, center.Y - half), right, MathF.Min(rect.Bottom, center.Y + half));
        }

        var top = end is { } topEnd && isReversed
            ? topEnd + half
            : rect.Top;
        var bottom = end is { } bottomEnd && !isReversed
            ? bottomEnd + half
            : rect.Bottom;
        return new PaintRect(MathF.Max(rect.Left, center.X - half), top, MathF.Min(rect.Right, center.X + half), bottom);
    }

    // The place and the size of a part in the slider, or null if it is missing
    private static PhysicalRect? FindPart(BoxFragment box, string name, PhysicalOffset offset)
    {
        foreach (var child in box.Children)
        {
            var childOffset = offset + child.Offset;
            if (child.Fragment.Node is LayoutContainer { PartName: { } childName } && childName == name)
            {
                return new PhysicalRect(childOffset, child.Fragment.Size);
            }

            if (FindPart(child.Fragment, name, childOffset) is { } part)
            {
                return part;
            }
        }

        return null;
    }

    // The options of a "datalist" element are short lines below the slider.
    private void DrawMarks(BoxFragment box, PaintRect rect, PhysicalOffset offset)
    {
        const float MarkWidth = 1;
        const float MarkHeight = 4;
        const float CenterDistance = 7;
        if (box.Node.Source is not InputElement { DataList: not null } slider || FindPart(box, PartNames.SliderTrack, offset) is not { } track)
        {
            return;
        }

        var style = box.Style;
        var direction = style.Direction;
        var zoom = style.EffectiveZoom;
        var thumb = FindPart(box, PartNames.SliderThumb, default)?.Size ?? default;
        var width = ControlPainter.GetLineWidth(MarkWidth, zoom);
        var height = ControlPainter.GetLineWidth(MarkHeight, zoom);
        var color = PaintColor.Create(style.Resolve(style.Text.Color));
        var start = direction.IsHorizontal
            ? track.Left.ToCeiling()
            : track.Top.ToCeiling();
        var trackLength = direction.IsHorizontal
            ? track.Size.Width.ToFloor()
            : track.Size.Height.ToFloor();
        var thumbLength = direction.IsHorizontal
            ? thumb.Width.ToFloor()
            : thumb.Height.ToFloor();

        // In Chromium, the start is a whole pixel, too.
        var firstPlace = MathF.Truncate(start + ((thumbLength - (MarkWidth * zoom)) / 2));
        foreach (var position in slider.FindSliderMarks())
        {
            var share = direction.HasReversedLines
                ? 1 - position
                : position;
            var place = (float)Math.Round(firstPlace + ((trackLength - thumbLength) * share), MidpointRounding.AwayFromZero);
            if (direction.IsHorizontal)
            {
                _list.Fill(PaintRect.FromSize(place, MathF.Floor(rect.Center.Y + (CenterDistance * zoom)), width, height), color);
            }
            else
            {
                var left = direction.WritingMode is CssValueKeyword.SidewaysRl
                    ? rect.Center.X - ((CenterDistance + MarkHeight) * zoom)
                    : rect.Center.X + (CenterDistance * zoom);
                _list.Fill(PaintRect.FromSize(MathF.Floor(left), place, height, width), color);
            }
        }
    }

    private void DrawTrackBorder(PaintRect track, ComputedStyle style, ControlColors colors)
    {
        var width = ControlPainter.GetLineWidth(1, style.EffectiveZoom);
        _list.DrawOutline(ControlPainter.Round(track.Expand(-width / 2), TrackRadius), width, null, colors.SliderBorder);
    }
}
