// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css.Shapes;
using HyperText.Css.Values;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Sizing;

// The part of an image that the property "object-view-box" chooses. The box displays this part
// instead of the whole image. The part can also be larger than the image.
internal static class ObjectViewBox
{
    // The result is relative to the image with this natural size, and null if the whole image
    // counts.
    public static PhysicalRect? Find(ComputedStyle style, PhysicalSize naturalSize)
    {
        if (style.Effect.ObjectViewBox is not CssInsetValue inset || naturalSize.Width <= LayoutUnit.Zero || naturalSize.Height <= LayoutUnit.Zero)
        {
            return null;
        }

        var width = naturalSize.Width.ToSingle();
        var height = naturalSize.Height.ToSingle();
        var left = Resolve(inset.Distances.Left, width);
        var top = Resolve(inset.Distances.Top, height);
        var right = left + MathF.Max(width - left - Resolve(inset.Distances.Right, width), 0);
        var bottom = top + MathF.Max(height - top - Resolve(inset.Distances.Bottom, height), 0);
        var offset = new PhysicalOffset(LayoutUnit.Floor(left), LayoutUnit.Floor(top));
        var size = new PhysicalSize(LayoutUnit.Ceiling(right) - offset.Left, LayoutUnit.Ceiling(bottom) - offset.Top);
        var isWhole = offset == default && size == naturalSize;
        return isWhole || right <= left || bottom <= top
            ? null
            : new PhysicalRect(offset, size);
    }

    private static float Resolve(CssValue length, float total)
    {
        return StyleLength.Create(length).ToSingle(total);
    }
}
