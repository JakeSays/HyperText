// Copyright 2012 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using Std.Html.Css;
using Std.Html.Css.Colors;
using Std.Html.Css.Values;
using Std.Html.Dom.Elements;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Forms;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Styles;
using Std.Html.Painting.Backgrounds;
using Std.Html.Painting.Boxes;
using Std.Html.Painting.Display;
using Std.Html.Painting.Geometry;
using Std.Html.Style;
using Std.Html.Style.Values;

namespace Std.Html.Painting.Forms;

// Draws form fields as the theme of Chromium for Linux and Windows does, unless the document defines their look.
internal sealed class ControlPainter
{
    private const float CheckMarkSize = 13;
    private const float TrackThickness = 8;
    private const float ThumbThickness = 16;
    private const float FieldRadius = 2;
    private const float TrackRadius = 40;

    // Below this difference between the accent color and the color around it, the other design has better colors.
    private const float SmallestContrast = 3;

    private readonly DisplayListBuilder _list;

    public ControlPainter(DisplayListBuilder list)
    {
        _list = list;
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

    // Draws the background and the border of a field if the theme defines them.
    public void Draw(BoxFragment box, PaintRect rect)
    {
        var style = box.Style;
        var colors = FindColors(box);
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
                DrawButton(rect, style, colors);
                break;
            case ControlAppearance.TextField:
            case ControlAppearance.TextArea:
            case ControlAppearance.SearchField:
                DrawTextField(rect, style, colors, true);
                break;
            case ControlAppearance.MenuList:
                if (!BorderShapes.HasRadius(style))
                {
                    DrawTextField(rect, style, colors, !style.Borders.IsZero);
                }

                DrawArrow(box, rect);
                break;
            case ControlAppearance.ProgressBar:
                DrawProgress(box, rect);
                break;
            case ControlAppearance.Slider:
                DrawSlider(box, rect);
                break;
            case ControlAppearance.SliderThumb:
                DrawThumb(box, rect);
                break;
            case ControlAppearance.SearchCancelButton:
            case ControlAppearance.SpinButton:
                // These are only visible while the user edits the field.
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
                ControlSymbols.DrawCalendar(_list, FindContentRect(box, rect), FindColors(box).Symbol);
                break;
            case ControlAppearance.ClockButton:
                ControlSymbols.DrawClock(_list, FindContentRect(box, rect), FindColors(box).Symbol);
                break;
            default:
                // All other fields are complete already.
                break;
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

    private static bool IsDisabled(BoxFragment box)
    {
        return box.Node.Source is HtmlElement { IsActuallyDisabled: true };
    }

    private static ControlColors FindColors(BoxFragment box)
    {
        return ControlColors.Find(box.Style.IsDark, IsDisabled(box));
    }

    // The colors for the neighborhood of the accent color. If the difference is too small, those of the other design are better.
    private static ControlColors FindColors(BoxFragment box, bool isOnFill)
    {
        var colors = FindColors(box);
        if (FindAccent(box) is not { } accent)
        {
            return colors;
        }

        var isDark = box.Style.IsDark;
        var otherColors = ControlColors.Find(!isDark, false);
        var contrast = GetContrast(accent, isOnFill ? colors.UsualFill : colors.UsualBackground);
        var otherContrast = GetContrast(accent, isOnFill ? otherColors.UsualFill : otherColors.UsualBackground);
        return contrast < SmallestContrast && contrast < otherContrast
            ? otherColors
            : colors;
    }

    private static float GetContrast(PaintColor first, PaintColor second)
    {
        const float Offset = 0.05f;
        var firstLuminance = first.GetLuminance() + Offset;
        var secondLuminance = second.GetLuminance() + Offset;
        return firstLuminance > secondLuminance
            ? firstLuminance / secondLuminance
            : secondLuminance / firstLuminance;
    }

    // The property "accent-color", or null if the document does not define it. A disabled field always has the usual color.
    private static PaintColor? FindAccent(BoxFragment box)
    {
        var style = box.Style;
        if (IsDisabled(box) || style.User.AccentColor is CssKeywordValue { Keyword: CssValueKeyword.Auto })
        {
            return null;
        }

        return CssColorComputer.FindColor(style.User.AccentColor, style.Resolve(style.Text.Color)) is { } color
            ? PaintColor.Create(color).WithAlpha(1)
            : null;
    }

    private static float GetLineWidth(float width, float zoom)
    {
        return MathF.Max(MathF.Floor(width * zoom), 1);
    }

    private static RoundedRect Round(PaintRect rect, float radius)
    {
        return new RoundedRect(rect, new CornerRadii(radius)).ConstrainRadii();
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
            ? FindColors(box, false)
            : FindColors(box);
        var mark = BeginMark(box, rect);
        var isVisible = DrawMarkBase(box, mark, FieldRadius, colors, isChecked, !isChecked && !isUndefined);
        if (isVisible && (isChecked || isUndefined))
        {
            _list.Fill(Round(mark, FieldRadius), FindAccent(box) ?? colors.Accent);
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
            ? FindColors(box, false)
            : FindColors(box);
        var mark = BeginMark(box, rect);
        var radius = mark.Width / 2;
        if (DrawMarkBase(box, mark, radius, colors, isChecked, true) && isChecked)
        {
            _list.Fill(Round(mark.Expand(-mark.Width * DotEdge), radius), FindAccent(box) ?? colors.Accent);
        }

        _list.Restore();
    }

    // Draws the background and the border of a check box or radio button. Returns false if nothing else has room in it.
    private bool DrawMarkBase(BoxFragment box, PaintRect mark, float radius, ControlColors colors, bool isChecked, bool hasBorder)
    {
        const float SmallestSize = 2;
        const float BackgroundInset = 0.2f;
        const float HalfLine = 0.5f;
        var borderColor = isChecked
            ? FindAccent(box) ?? colors.Accent
            : colors.Border;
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

    // The part of a slider or bar around its center line. The end is the place up to which the value reaches, or null for all.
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

    private void DrawSlider(BoxFragment box, PaintRect rect)
    {
        var style = box.Style;
        var isHorizontal = style.Direction.IsHorizontal;
        var isReversed = style.Direction.HasReversedLines;
        var colors = IsDisabled(box)
            ? FindColors(box)
            : FindColors(box, true);
        var thickness = TrackThickness * style.EffectiveZoom;
        var track = AlignTrack(rect, isHorizontal, isReversed, thickness);

        // The button covers the ends of the track completely.
        track = isHorizontal
            ? new PaintRect(track.Left + 1, track.Top, track.Right - 1, track.Bottom)
            : new PaintRect(track.Left, track.Top + 1, track.Right, track.Bottom - 1);
        var shape = Round(track, TrackRadius);
        _list.Fill(shape, colors.Fill);
        var thumb = FindThumb(box, default);
        var end = isHorizontal
            ? rect.Left + thumb.X
            : rect.Top + thumb.Y;
        _list.Save();
        _list.Clip(new RoundedRect(AlignTrack(rect, isHorizontal, isReversed, thickness, end)));
        _list.Fill(shape, FindAccent(box) ?? colors.SliderAccent);
        _list.Restore();
        DrawTrackBorder(track, style, colors);
    }

    private void DrawThumb(BoxFragment box, PaintRect rect)
    {
        const float Inset = 0.5f;
        var radius = MathF.Max(rect.Width, rect.Height) / 2;
        var colors = IsDisabled(box)
            ? FindColors(box)
            : FindColors(box, true);
        _list.Fill(Round(rect.Expand(-Inset), radius), FindAccent(box) ?? colors.SliderAccent);
    }

    private void DrawTrackBorder(PaintRect track, ComputedStyle style, ControlColors colors)
    {
        var width = GetLineWidth(1, style.EffectiveZoom);
        _list.DrawOutline(Round(track.Expand(-width / 2), TrackRadius), width, null, colors.SliderBorder);
    }

    // The place of the button in the slider. Without a button, the value starts at the start.
    private static Vector2 FindThumb(BoxFragment box, Vector2 offset)
    {
        foreach (var child in box.Children)
        {
            var childOffset = offset + new Vector2(child.Offset.Left.ToSingle(), child.Offset.Top.ToSingle());
            if (child.Fragment.Node is LayoutBlock { Traits.ThumbPosition: not null })
            {
                return new Vector2(MathF.Round(childOffset.X, MidpointRounding.AwayFromZero), MathF.Round(childOffset.Y, MidpointRounding.AwayFromZero));
            }

            var thumb = FindThumb(child.Fragment, childOffset);
            if (thumb != Vector2.Zero)
            {
                return thumb;
            }
        }

        return Vector2.Zero;
    }

    private void DrawProgress(BoxFragment box, PaintRect rect)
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
        var colors = FindColors(box, true);
        var thickness = (isHorizontal ? rect.Height : rect.Width) * TrackThickness / ThumbThickness;
        var track = AlignTrack(rect, isHorizontal, false, thickness);
        var shape = Round(track, TrackRadius);
        _list.Save();
        if (style.Direction.HasReversedLines)
        {
            var center = new Vector3(rect.Center, 0);
            _list.Transform(isHorizontal
                ? Matrix4x4.CreateScale(-1, 1, 1, center)
                : Matrix4x4.CreateScale(1, -1, 1, center));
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
        var accent = FindAccent(box) ?? colors.Accent;
        if (isKnown)
        {
            _list.Save();
            _list.Clip(shape);
            _list.Fill(value, accent);
            _list.Restore();
        }
        else
        {
            _list.Fill(Round(value, TrackRadius), accent);
        }

        DrawTrackBorder(track, style, colors);
        _list.Restore();
    }
}
