// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Layout.Backgrounds;
using HyperText.Layout.Borders;
using HyperText.Layout.Boxes;
using HyperText.Layout.Forms;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Painting.Backgrounds;
using HyperText.Painting.Display;
using HyperText.Painting.Forms;
using HyperText.Style;

namespace HyperText.Painting.Boxes;

// Draws everything that belongs to a box itself: its shadows, its background and its border.
internal sealed class BoxPainter
{
    private readonly DisplayListBuilder _list;
    private readonly BackgroundPainter _backgrounds;
    private readonly ImageProvider _images;
    private readonly ControlPainter _controls;

    public BoxPainter(DisplayListBuilder list, BackgroundPainter backgrounds, ImageProvider images)
    {
        _controls = new ControlPainter(list);
        _list = list;
        _backgrounds = backgrounds;
        _images = images;
    }

    // The border can be missing, because a table with shared borders draws them itself. The symbol
    // is directly above the background. The gap is the place where the border is not visible.
    public void Draw(
        ComputedStyle style,
        BackgroundArea area,
        bool hasBackground = true,
        bool hasBorder = true,
        Action? drawText = null,
        Action? drawSymbol = null,
        PhysicalRect borderGap = default,
        PhysicalStrut? sharedBorders = null)
    {
        var rect = area.PaintRect;
        var sides = area.Sides;
        ShadowPainter.DrawOuter(_list, style, rect, sides, hasBackground);
        var borderImage = hasBorder && !BorderPath.Exists(style)
            ? BorderImage.Find(style, _images)
            : null;

        // Round corners do not have an effect on the image, so it must not be cut together with the
        // background.
        var bleedAvoidance = hasBackground && borderImage is null
            ? FindBleedAvoidance(style, sides, hasBorder)
            : BleedAvoidance.None;
        if (bleedAvoidance is BleedAvoidance.ClipLayer)
        {
            _list.Save();
            _list.Clip(BorderShapes.GetBorder(style, rect, sides));
            _list.BeginLayer(1);
        }

        if (hasBackground)
        {
            _backgrounds.Draw(style, style, area, bleedAvoidance, drawText);
        }

        drawSymbol?.Invoke();
        ShadowPainter.DrawInner(_list, style, rect, sides, sharedBorders);
        if (hasBorder)
        {
            var hasGap = !borderGap.IsEmpty;
            if (hasGap)
            {
                _list.Save();
                _list.ClipOut(new RoundedRect(PaintRect.Snap(borderGap)));
            }

            if (borderImage is null)
            {
                BorderPainter.Draw(_list, style, rect, sides, bleedAvoidance);
            }
            else
            {
                BorderImagePainter.Draw(_list, style, borderImage, area);
            }

            if (hasGap)
            {
                _list.Restore();
            }
        }

        if (bleedAvoidance is BleedAvoidance.ClipLayer)
        {
            _list.Restore();
            _list.Restore();
        }
    }

    // Draws a form field. The theme does so, except for the parts that belong to the style.
    public void DrawControl(BoxFragment box, BackgroundArea area)
    {
        var style = box.Style;
        var rect = ControlRules.Snap(area.PaintRect, style.Rare.ControlAppearance);
        if (ControlRules.IsDrawnByTheme(style))
        {
            ShadowPainter.DrawOuter(_list, style, area.PaintRect, area.Sides);
            _controls.Draw(box, rect, area.PaintRect.Offset);
            ShadowPainter.DrawInner(_list, style, area.PaintRect, area.Sides);
            return;
        }

        Draw(style, area, true, ControlRules.HasStyledBorder(style.Rare.ControlAppearance), null, () => _controls.DrawSymbol(box, rect));
    }

    private static BleedAvoidance FindBleedAvoidance(ComputedStyle style, BoxSides sides, bool hasBorder)
    {
        if (!BorderShapes.HasRadius(style))
        {
            return BleedAvoidance.None;
        }

        var hasColor = style.Resolve(style.Background.BackgroundColor).Alpha > 0;
        var imageCount = BackgroundImages.Count(style.Background.BackgroundImage);
        var hasImage = imageCount > 0;
        if (!hasColor && !hasImage)
        {
            return BleedAvoidance.None;
        }

        if (!hasBorder || style.Borders.IsZero)
        {
            var hasSeveralLayers = hasImage && (hasColor || imageCount > 1);
            return hasSeveralLayers
                ? BleedAvoidance.ClipLayer
                : BleedAvoidance.None;
        }

        return Array.TrueForAll(BorderEdge.Create(style, sides), static edge => edge.ObscuresBackgroundEdge)
            ? BleedAvoidance.ShrinkBackground
            : BleedAvoidance.ClipLayer;
    }
}
