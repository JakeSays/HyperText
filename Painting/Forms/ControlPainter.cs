// Copyright 2012 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using HyperText.Dom.Elements;
using HyperText.Layout.Forms;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Painting.Backgrounds;
using HyperText.Painting.Boxes;
using HyperText.Painting.Display;
using HyperText.Painting.Geometry;
using HyperText.Painting.Scrolling;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Painting.Forms;

// Draws form fields as the theme of Chromium for Linux and Windows does, unless the document defines their look.
internal sealed class ControlPainter
{
    private const float CheckMarkSize = 13;
    private const float FieldRadius = 2;

    private readonly DisplayListBuilder _list;
    private readonly TrackPainter _tracks;

    public ControlPainter(DisplayListBuilder list)
    {
        _list = list;
        _tracks = new TrackPainter(list);
    }

    // Whether the border of the style is also visible. For most fields, the theme draws another one.
    public static bool HasStyledBorder(ControlAppearance appearance)
    {
        return appearance is
            ControlAppearance.MenuListButton or
            ControlAppearance.SearchField or
            ControlAppearance.ListBox or
            ControlAppearance.CalendarButton or
            ControlAppearance.ClockButton;
    }

    // Whether the theme defines the background and the border of a field. Otherwise, the style does.
    public static bool IsDrawnByTheme(ComputedStyle style)
    {
        switch (style.Rare.ControlAppearance)
        {
            case ControlAppearance.CheckBox:
            case ControlAppearance.RadioButton:
            case ControlAppearance.Button:
            case ControlAppearance.PushButton:
            case ControlAppearance.ColorButton:
            case ControlAppearance.MenuList:
            case ControlAppearance.ProgressBar:
            case ControlAppearance.Slider:
            case ControlAppearance.SliderThumb:
            case ControlAppearance.SearchCancelButton:
            case ControlAppearance.SpinButton:
                return true;
            case ControlAppearance.TextField:
            case ControlAppearance.TextArea:
            case ControlAppearance.SearchField:
                return !BorderShapes.HasRadius(style) && BackgroundLayer.CountImages(style.Background.BackgroundImage) == 0;
            case ControlAppearance.None:
            case ControlAppearance.ListBox:
            case ControlAppearance.MenuListButton:
            case ControlAppearance.Meter:
            case ControlAppearance.CalendarButton:
            case ControlAppearance.ClockButton:
                return false;
            default:
                throw new ArgumentException("The appearance is not defined.", nameof(style));
        }
    }

    // The whole pixels for a field. A check box always has the same size, even if its place is between two pixels.
    public static PaintRect Snap(PhysicalRect rect, ControlAppearance appearance)
    {
        return appearance is ControlAppearance.CheckBox or ControlAppearance.RadioButton
            ? PaintRect.FromSize(
                rect.Left.ToNearestInteger(),
                rect.Top.ToNearestInteger(),
                rect.Size.Width.ToNearestInteger(),
                rect.Size.Height.ToNearestInteger())
            : PaintRect.Snap(rect);
    }

    // The width of a line of the theme in whole pixels
    public static float GetLineWidth(float width, float zoom)
    {
        return MathF.Max(MathF.Floor(width * zoom), 1);
    }

    public static RoundedRect Round(PaintRect rect, float radius)
    {
        return new RoundedRect(rect, new CornerRadii(radius)).ConstrainRadii();
    }

    // Draws the background and the border of a field if the theme defines them. The rectangle consists of whole pixels, in contrast to the offset, which is the
    // place of the field on the page.
    public void Draw(BoxFragment box, PaintRect rect, PhysicalOffset offset)
    {
        var style = box.Style;
        switch (style.Rare.ControlAppearance)
        {
            case ControlAppearance.CheckBox:
                DrawCheckBox(box, rect);
                break;
            case ControlAppearance.RadioButton:
                DrawRadioButton(box, rect);
                break;
            case ControlAppearance.Button:
            case ControlAppearance.PushButton:
            case ControlAppearance.ColorButton:
                DrawButton(rect, style, ControlColorFinder.Find(box));
                break;
            case ControlAppearance.TextField:
            case ControlAppearance.TextArea:
            case ControlAppearance.SearchField:
                DrawTextField(rect, style, ControlColorFinder.Find(box), true);
                break;
            case ControlAppearance.MenuList:
                if (!BorderShapes.HasRadius(style))
                {
                    DrawTextField(rect, style, ControlColorFinder.Find(box), !style.Borders.IsZero);
                }

                DrawArrow(box, rect);
                break;
            case ControlAppearance.ProgressBar:
                _tracks.DrawProgress(box, rect);
                break;
            case ControlAppearance.Slider:
                _tracks.DrawSlider(box, rect, offset);
                break;
            case ControlAppearance.SliderThumb:
                _tracks.DrawThumb(box, rect);
                break;
            case ControlAppearance.SearchCancelButton:
                DrawCancelMark(FindContentRect(box, rect), ControlColorFinder.Find(box));
                break;
            case ControlAppearance.SpinButton:
                DrawSpinButton(box, rect);
                break;
            default:
                throw new ArgumentException("The theme does not draw this field.", nameof(box));
        }
    }

    // Draws the symbols over the background of the style.
    public void DrawSymbol(BoxFragment box, PaintRect rect)
    {
        switch (box.Style.Rare.ControlAppearance)
        {
            case ControlAppearance.MenuListButton:
                DrawArrow(box, rect);
                break;
            case ControlAppearance.CalendarButton:
                ControlSymbols.DrawCalendar(_list, FindContentRect(box, rect), ControlColorFinder.Find(box).Symbol);
                break;
            case ControlAppearance.ClockButton:
                ControlSymbols.DrawClock(_list, FindContentRect(box, rect), ControlColorFinder.Find(box).Symbol);
                break;
            case ControlAppearance.None:
            case ControlAppearance.Button:
            case ControlAppearance.PushButton:
            case ControlAppearance.ColorButton:
            case ControlAppearance.CheckBox:
            case ControlAppearance.RadioButton:
            case ControlAppearance.ListBox:
            case ControlAppearance.MenuList:
            case ControlAppearance.Meter:
            case ControlAppearance.ProgressBar:
            case ControlAppearance.SearchField:
            case ControlAppearance.TextField:
            case ControlAppearance.TextArea:
            case ControlAppearance.Slider:
            case ControlAppearance.SliderThumb:
            case ControlAppearance.SearchCancelButton:
            case ControlAppearance.SpinButton:
                // These are complete already.
                break;
            default:
                throw new ArgumentException("The appearance is not defined.", nameof(box));
        }
    }

    private static PaintRect FindContentRect(BoxFragment box, PaintRect rect)
    {
        var edges = box.Borders + box.Padding;
        return new PaintRect(
            rect.Left + edges.Left.ToSingle(),
            rect.Top + edges.Top.ToSingle(),
            rect.Right - edges.Right.ToSingle(),
            rect.Bottom - edges.Bottom.ToSingle());
    }

    private void DrawButton(PaintRect rect, ComputedStyle style, ControlColors colors)
    {
        const float SmallestSize = 5;
        if (rect.Width < SmallestSize || rect.Height < SmallestSize)
        {
            _list.Fill(rect, colors.ButtonFill);
            return;
        }

        DrawField(rect, style, colors, colors.ButtonFill, colors.ButtonBorder, true);
    }

    private void DrawTextField(PaintRect rect, ComputedStyle style, ControlColors colors, bool hasBorder)
    {
        // As in Chromium, the background color of the style only decides whether there is a background.
        PaintColor? fill = style.Resolve(style.Background.BackgroundColor).Alpha > 0
            ? colors.Background
            : null;
        PaintColor? border = hasBorder
            ? colors.Border
            : null;
        DrawField(rect, style, colors, fill, border, false);
    }

    private void DrawField(PaintRect rect, ComputedStyle style, ControlColors colors, PaintColor? fill, PaintColor? border, bool hasSoftEdges)
    {
        var width = GetLineWidth(1, style.EffectiveZoom);
        var shape = Round(rect.Expand(-width / 2), GetLineWidth(FieldRadius, style.EffectiveZoom));
        if (fill is { } fillColor)
        {
            if (colors.LowestLayer is { } layer)
            {
                _list.Fill(shape, layer);
            }

            _list.Fill(shape, fillColor, 0, hasSoftEdges);
        }

        if (border is { } borderColor)
        {
            _list.DrawOutline(shape, width, null, borderColor, hasSoftEdges);
        }
    }

    // The theme draws a mark with its usual size, and the zoom makes everything in it larger.
    private PaintRect BeginMark(BoxFragment box, PaintRect rect)
    {
        var zoom = box.Style.EffectiveZoom;
        _list.Save();
        _list.Transform(Matrix4x4.CreateScale(zoom, zoom, 1, new Vector3(rect.TopLeft, 0)));
        var width = MathF.Truncate(rect.Width / zoom);
        var height = MathF.Truncate(rect.Height / zoom);
        if (zoom != 1)
        {
            // The enlarged mark ends within a pixel, which Chromium leaves out or fills completely.
            _list.Clip(PaintRect.FromSize(rect.Left, rect.Top, width, height), false);
        }

        var size = MathF.Min(width, height);
        return PaintRect.FromSize(rect.Left + ((width - size) / 2), rect.Top + ((height - size) / 2), size, size);
    }

    private void DrawCheckBox(BoxFragment box, PaintRect rect)
    {
        const float DashWidth = 8;
        const float DashHeight = 2;
        const float MarkEdge = 0.2f;
        const float MarkWidth = 0.16f;
        var input = box.Node.Source as InputElement;
        var isUndefined = input is { IsIndeterminate: true };
        var isChecked = input is { IsChecked: true };
        var colors = isChecked
            ? ControlColorFinder.FindForAccent(box, false)
            : ControlColorFinder.Find(box);
        var accent = ControlColorFinder.FindAccent(box, colors, colors.Accent);
        var borderColor = isChecked
            ? accent
            : colors.Border;
        var mark = BeginMark(box, rect);
        var isVisible = DrawMarkBase(mark, FieldRadius, colors, borderColor, !isChecked && !isUndefined);
        if (isVisible && (isChecked || isUndefined))
        {
            _list.Fill(Round(mark, FieldRadius), accent);
        }

        if (isVisible && isUndefined)
        {
            var insetX = (CheckMarkSize - DashWidth) / 2 * mark.Width / CheckMarkSize;
            var insetY = (CheckMarkSize - DashHeight) / 2 * mark.Height / CheckMarkSize;
            var dash = new PaintRect(mark.Left + insetX, mark.Top + insetY, mark.Right - insetX, mark.Bottom - insetY);
            _list.Fill(Round(dash, FieldRadius), colors.Background);
        }
        else if (isVisible && isChecked)
        {
            var start = new Vector2(mark.Left + (mark.Width * MarkEdge), mark.Center.Y);
            var middle = start + (new Vector2(mark.Width, mark.Height) * MarkEdge);
            var end = new Vector2(mark.Right - (mark.Width * MarkEdge), mark.Top + (mark.Height * MarkEdge));
            _list.DrawPath(PaintPath.CreateLines([start, middle, end]), colors.Background, mark.Height * MarkWidth);
        }

        _list.Restore();
    }

    private void DrawRadioButton(BoxFragment box, PaintRect rect)
    {
        const float DotEdge = 0.2f;
        var isChecked = box.Node.Source is InputElement { IsChecked: true };
        var colors = isChecked
            ? ControlColorFinder.FindForAccent(box, false)
            : ControlColorFinder.Find(box);
        var accent = ControlColorFinder.FindAccent(box, colors, colors.Accent);
        var borderColor = isChecked
            ? accent
            : colors.Border;
        var mark = BeginMark(box, rect);
        var radius = mark.Width / 2;
        if (DrawMarkBase(mark, radius, colors, borderColor, true) && isChecked)
        {
            _list.Fill(Round(mark.Expand(-mark.Width * DotEdge), radius), accent);
        }

        _list.Restore();
    }

    // Draws the background and the border of a check box or radio button. Returns false if nothing else has room in it.
    private bool DrawMarkBase(PaintRect mark, float radius, ControlColors colors, PaintColor borderColor, bool hasBorder)
    {
        const float SmallestSize = 2;
        const float BackgroundInset = 0.2f;
        const float HalfLine = 0.5f;
        if (mark.Width <= SmallestSize)
        {
            _list.Fill(mark, borderColor);
            return false;
        }

        // The background is a bit smaller than the border, or else it would be visible around the border.
        var background = Round(mark.Expand(-BackgroundInset), radius);
        if (colors.LowestLayer is { } layer)
        {
            _list.Fill(background, layer);
        }

        _list.Fill(background, colors.Background);
        if (hasBorder)
        {
            _list.DrawOutline(Round(mark.Expand(-HalfLine), radius), 1, null, borderColor);
        }

        return true;
    }

    // The cross that clears a search field. It is a bit smaller than the box, and its lines end with right angles.
    private void DrawCancelMark(PaintRect rect, ControlColors colors)
    {
        const float LineEnd = 0.39f;
        const float LineEdge = 0.08f;
        const float Crossing = 2 * LineEdge;
        const float Outside = LineEnd + LineEdge;
        const float Inside = LineEnd - LineEdge;
        ReadOnlySpan<Vector2> corners =
        [
            new(-Inside, -Outside), new(0, -Crossing), new(Inside, -Outside), new(Outside, -Inside), new(Crossing, 0), new(Outside, Inside),
            new(Inside, Outside), new(0, Crossing), new(-Inside, Outside), new(-Outside, Inside), new(-Crossing, 0), new(-Outside, -Inside),
        ];
        var size = MathF.Min(rect.Width, rect.Height);
        var points = new Vector2[corners.Length];
        for (var i = 0; i < points.Length; i++)
        {
            points[i] = rect.Center + (corners[i] * size);
        }

        _list.Save();
        _list.ClipPolygon(points, true);
        _list.Fill(rect, new LinearGradientFill(default, new Vector2(0, rect.Height), colors.CancelMark, GradientSpread.Pad), rect.TopLeft);
        _list.Restore();
    }

    // The two arrows of a field for numbers. The upper one increases the number, or the right one in vertical text.
    private void DrawSpinButton(BoxFragment box, PaintRect rect)
    {
        var state = ControlColorFinder.FindState(box);
        var isAtIncrease = box.Node.Tree.Engine.IsAtIncrease;
        var increaseState = isAtIncrease
            ? state
            : ControlState.Normal;
        var decreaseState = isAtIncrease
            ? ControlState.Normal
            : state;
        var colors = new ScrollbarColors(box.Style);
        if (box.Style.Direction.IsHorizontal)
        {
            var height = MathF.Floor(rect.Height / 2);
            var up = PaintRect.FromSize(rect.Left, rect.Top, rect.Width, height);
            DrawSpinArrow(up, false, true, increaseState, colors);
            DrawSpinArrow(up.Move(0, height), false, false, decreaseState, colors);
            return;
        }

        var width = MathF.Floor(rect.Width / 2);
        var left = PaintRect.FromSize(rect.Left, rect.Top, width, rect.Height);
        DrawSpinArrow(left, true, true, decreaseState, colors);
        DrawSpinArrow(left.Move(width, 0), true, false, increaseState, colors);
    }

    private void DrawSpinArrow(PaintRect rect, bool isHorizontal, bool isBack, ControlState state, ScrollbarColors colors)
    {
        var color = state is ControlState.Hovered or ControlState.Pressed
            ? colors.HoveredThumb
            : colors.Thumb;
        ArrowButtonPainter.Draw(_list, rect, isHorizontal, isBack, state is ControlState.Pressed, colors.Track, color);
    }

    // The arrow at the end of a list that only displays one option
    private void DrawArrow(BoxFragment box, PaintRect rect)
    {
        const float ArrowSize = 8;
        const float LineWidth = 2;
        var style = box.Style;
        var spaceSize = MenuListTraits.GetArrowSpace(style, box.Node.Tree.ScreenScale);
        var size = ArrowSize * spaceSize / ThemeSizes.MenuArrow;
        var borders = style.Borders;
        var isReversed = style.Direction.HasReversedLines;
        if (!style.Direction.IsHorizontal)
        {
            DrawSideArrow(rect, style, spaceSize, size);
            return;
        }

        var x = isReversed
            ? rect.Left + MathF.Floor(borders.Left.ToSingle()) + ((spaceSize - size) / 2)
            : rect.Right - MathF.Floor(borders.Right.ToSingle()) - ((spaceSize + size) / 2);
        var width = MathF.Truncate(size);
        var height = MathF.Floor(width / 2);
        var top = rect.Top + MathF.Floor(rect.Height / 2) - MathF.Floor(height / 2);
        var arrow = PaintRect.FromSize(MathF.Truncate(x), top, width, height).Intersect(rect);
        if (arrow.IsEmpty)
        {
            return;
        }

        if (arrow.Width != width || arrow.Height != height)
        {
            // A small list also has a small arrow with the same shape.
            var newHeight = MathF.Min(arrow.Height, MathF.Floor(arrow.Width / 2));
            var newWidth = newHeight * 2;
            arrow = PaintRect.FromSize(
                MathF.Truncate(x) + MathF.Floor((width - newWidth) / 2),
                rect.Top + MathF.Floor(rect.Height / 2) - MathF.Floor(newHeight / 2),
                newWidth,
                newHeight);
        }

        var tip = new Vector2(arrow.Left + MathF.Floor(arrow.Width / 2), arrow.Bottom);
        var path = PaintPath.CreateLines([arrow.TopLeft, tip, arrow.TopRight]);
        _list.DrawPath(path, PaintColor.Create(style.Resolve(style.Text.Color)), LineWidth);
    }

    // The same arrow in a list whose lines run down. It points to the side on which the next line is.
    private void DrawSideArrow(PaintRect rect, ComputedStyle style, float spaceSize, float size)
    {
        const float LineWidth = 2;
        var borders = style.Borders;
        var y = style.Direction.HasReversedLines
            ? rect.Top + MathF.Floor(borders.Bottom.ToSingle()) + ((spaceSize - size) / 2)
            : rect.Bottom - MathF.Floor(borders.Top.ToSingle()) - ((spaceSize + size) / 2);
        var height = MathF.Truncate(size);
        var width = MathF.Floor(height / 2);
        var left = rect.Left + MathF.Floor(rect.Width / 2) - MathF.Floor(width / 2);
        var arrow = PaintRect.FromSize(left, MathF.Truncate(y), width, height);
        var middle = arrow.Top + MathF.Floor(arrow.Height / 2);
        var path = style.Direction.HasReversedBlocks
            ? PaintPath.CreateLines([arrow.TopRight, new Vector2(arrow.Left, middle), arrow.BottomRight])
            : PaintPath.CreateLines([arrow.TopLeft, new Vector2(arrow.Right, middle), arrow.BottomLeft]);
        _list.DrawPath(path, PaintColor.Create(style.Resolve(style.Text.Color)), LineWidth);
    }
}
