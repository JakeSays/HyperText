// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Numerics;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Painting.Backgrounds;
using HyperText.Painting.Boxes;
using HyperText.Painting.Display;
using HyperText.Painting.Geometry;
using HyperText.Painting.Svg;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Painting.Filters;

// Creates the calculation for the property "-webkit-box-reflect". It shows the finished box a second time beside it, as in a mirror.
internal static class ReflectionFactory
{
    public static bool HasReflection(ComputedStyle style)
    {
        return style.Rare.WebkitBoxReflect is CssListValue;
    }

    // The coordinates start at the corner of the box on whole pixels. The input is the box with its other filters, or null for the box itself.
    public static PaintFilter? Create(SvgScene scene, ComputedStyle style, BackgroundArea area, PaintFilter? input)
    {
        if (style.Rare.WebkitBoxReflect is not CssListValue { Values: [CssKeywordValue side, var distance, .. var masks] })
        {
            return input;
        }

        var rect = area.PaintRect;
        var size = PaintRect.Snap(rect).Size;
        var isVertical = side.Keyword is CssValueKeyword.Above or CssValueKeyword.Below;
        var length = isVertical
            ? size.Y
            : size.X;
        var gap = StyleLength.Create(distance).ToSingle(length);
        var edge = side.Keyword is CssValueKeyword.Above or CssValueKeyword.Left
            ? -gap
            : (2 * length) + gap;
        var mirror = isVertical
            ? new Matrix3x2(1, 0, 0, -1, 0, edge)
            : new Matrix3x2(-1, 0, 0, 1, edge, 0);
        var image = masks is [CssBorderImageValue mask]
            ? BorderImage.Find(style, scene.Images, mask)
            : null;
        var reflection = image is null
            ? input
            : AddMask(scene, style, image, area, input);
        return new BlendFilter(input, new MatrixFilter(reflection, mirror), PaintBlendMode.Normal, null);
    }

    // Only the places are visible where the mask has a color.
    private static PaintFilter AddMask(SvgScene scene, ComputedStyle style, BorderImage image, BackgroundArea area, PaintFilter? input)
    {
        var rect = new PhysicalRect(default, area.PaintRect.Size);
        var list = new DisplayListBuilder(scene.Limits);
        BorderImagePainter.Draw(list, style, image, new BackgroundArea(rect, area.Borders, area.Padding));
        var bounds = PaintRect.FromExactRect(rect.Expand(image.FindOutsets(style))).RoundUp();
        return new BlendFilter(input, new DrawingFilter(list.Build(), bounds), PaintBlendMode.SourceIn, bounds);
    }
}
