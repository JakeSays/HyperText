// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using Std.Html.Css;
using Std.Html.Css.Values;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Styles;
using Std.Html.Painting.Display;
using Std.Html.Painting.Geometry;
using Std.Html.Painting.Images;
using Std.Html.Style;
using Std.Html.Style.Values;

namespace Std.Html.Painting.Boxes;

// Draws the image of an element such as "img" into its box.
internal static class ImagePainter
{
    // The rectangle is that of the box with its border.
    public static void Draw(DisplayListBuilder list, LayoutReplaced box, BoxFragment fragment, PhysicalRect rect)
    {
        var content = box.Content;
        var contentRect = rect.Shrink(fragment.Borders + fragment.Padding);
        if (content?.Image is not ImageFile file || contentRect.IsEmpty)
        {
            return;
        }

        var style = box.Style;
        var imageRect = FindImageRect(style, contentRect, content);
        var destination = PaintRect.Snap(imageRect);
        var visible = destination.Intersect(PaintRect.Snap(contentRect));
        if (visible.IsEmpty || file.GetImage(destination.Size, style.EffectiveZoom, style.IsDark) is not { } image)
        {
            return;
        }

        var scaleX = image.Width / destination.Width;
        var scaleY = image.Height / destination.Height;
        var source = PaintRect.FromSize(
            (visible.Left - destination.Left) * scaleX,
            (visible.Top - destination.Top) * scaleY,
            visible.Width * scaleX,
            visible.Height * scaleY);
        var isRounded = BorderShapes.HasRadius(style);
        if (isRounded)
        {
            // The corners cut the image too.
            var borders = fragment.Borders + fragment.Padding;
            var widths = new EdgeWidths(
                borders.Top.ToNearestInteger(),
                borders.Right.ToNearestInteger(),
                borders.Bottom.ToNearestInteger(),
                borders.Left.ToNearestInteger());
            list.Save();
            list.Clip(BorderShapes.GetExpandedBorder(style, rect, widths * -1, BoxSides.All));
        }

        list.Add(new ImageStep(image, source, visible, style.Shape.ImageRendering is CssValueKeyword.Pixelated));
        if (isRounded)
        {
            list.Restore();
        }
    }

    // The place of the whole image, for the properties "object-fit" and "object-position"
    private static PhysicalRect FindImageRect(ComputedStyle style, PhysicalRect rect, ReplacedContent content)
    {
        var size = FindImageSize(style, rect.Size, content);
        var position = style.Effect.ObjectPosition as CssPairValue;
        var x = position is null
            ? StyleLength.CreatePercentage(50)
            : StyleLength.Create(position.First);
        var y = position is null
            ? StyleLength.CreatePercentage(50)
            : StyleLength.Create(position.Second);
        var offset = new PhysicalOffset(
            x.ToLayoutUnit(rect.Size.Width - size.Width),
            y.ToLayoutUnit(rect.Size.Height - size.Height));
        return new PhysicalRect(rect.Offset + offset, size);
    }

    private static PhysicalSize FindImageSize(ComputedStyle style, PhysicalSize boxSize, ReplacedContent content)
    {
        var fit = style.Effect.ObjectFit;
        if (fit is CssValueKeyword.Fill || content.FindRatio() is not { } ratio)
        {
            return boxSize;
        }

        var size = content.Scale(style.EffectiveZoom).FindSize(new Vector2(boxSize.Width.ToSingle(), boxSize.Height.ToSingle()));
        var naturalSize = new PhysicalSize(LayoutUnit.FromPixels(size.X), LayoutUnit.FromPixels(size.Y));
        switch (fit)
        {
            case CssValueKeyword.Contain:
                return Fit(boxSize, ratio, false);
            case CssValueKeyword.Cover:
                return Fit(boxSize, ratio, true);
            case CssValueKeyword.None:
                return naturalSize;
            case CssValueKeyword.ScaleDown:
                var fittingSize = Fit(boxSize, ratio, false);
                return fittingSize.Width > naturalSize.Width
                    ? naturalSize
                    : fittingSize;
            default:
                throw new InvalidOperationException("The value of the property \"object-fit\" is not defined.");
        }
    }

    private static PhysicalSize Fit(PhysicalSize boxSize, PhysicalSize ratio, bool coversBox)
    {
        var height = boxSize.Width.Scale(ratio.Height, ratio.Width);
        var usesWidth = coversBox
            ? height >= boxSize.Height
            : height <= boxSize.Height;
        return usesWidth
            ? new PhysicalSize(boxSize.Width, height)
            : new PhysicalSize(boxSize.Height.Scale(ratio.Width, ratio.Height), boxSize.Height);
    }
}
