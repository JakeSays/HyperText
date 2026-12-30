// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Painting.Display;
using HyperText.Painting.Geometry;
using HyperText.Painting.Images;
using HyperText.Painting.Layers;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Painting.Boxes;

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
        if (file is StyledImageFile styledFile)
        {
            file = styledFile.WithStyle(style);
        }

        var imageRect = FindImageRect(style, contentRect, content);
        var destination = PaintRect.Snap(imageRect);
        var endsAtContent = ClipMargin.EndsAtContent(fragment);
        var visible = endsAtContent
            ? destination.Intersect(PaintRect.Snap(contentRect))
            : destination;
        // A drawing fits to the exact size. The whole pixels only distort the finished image.
        var exactSize = PaintRect.FromExactRect(imageRect).Size;
        if (visible.IsEmpty || file.GetImage(exactSize, style.EffectiveZoom, style.IsDark) is not { } image)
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
        // The corners of the border cut the image too.
        var shape = endsAtContent
            ? BorderShapes.FindContentShape(style, rect, fragment.Borders + fragment.Padding)
            : BoxClips.FindOverflowClip(fragment, rect.Offset);
        if (shape is not null)
        {
            list.Save();
            list.Clip(shape.Value);
        }

        list.Add(new ImageStep(image, source, visible, style.HasSharpPixels));
        if (shape is not null)
        {
            list.Restore();
        }
    }

    // The place of the image of a box, whose rectangle includes the border. The result is empty if the image is missing.
    public static PhysicalRect FindImageRect(LayoutReplaced box, BoxFragment fragment, PhysicalRect rect)
    {
        return box.Content is { Image: ImageFile } content
            ? FindImageRect(box.Style, rect.Shrink(fragment.Borders + fragment.Padding), content)
            : default;
    }

    // The place of the whole image, for the properties "object-fit", "object-position" and "object-view-box"
    public static PhysicalRect FindImageRect(ComputedStyle style, PhysicalRect rect, ReplacedContent content)
    {
        if (content.Image is SvgFileView { IsFrame: true })
        {
            return rect;
        }

        if (content.Width is not { } width || content.Height is not { } height)
        {
            return FindFittingRect(style, rect, content);
        }

        var zoom = style.EffectiveZoom;
        var naturalSize = new PhysicalSize(LayoutUnit.Round(width * zoom), LayoutUnit.Round(height * zoom));
        if (ObjectViewBox.Find(style, naturalSize) is not { } viewBox)
        {
            return FindFittingRect(style, rect, content);
        }

        // The chosen part fits into the box, and the rest of the image has the same scale around it.
        var part = new ReplacedContent(viewBox.Size.Width.ToSingle() / zoom, viewBox.Size.Height.ToSingle() / zoom);
        var partRect = FindFittingRect(style, rect, part);
        if (partRect.IsEmpty)
        {
            return partRect;
        }

        var offset = new PhysicalOffset(
            viewBox.Offset.Left.Scale(partRect.Size.Width, viewBox.Size.Width),
            viewBox.Offset.Top.Scale(partRect.Size.Height, viewBox.Size.Height));
        var size = new PhysicalSize(
            naturalSize.Width.Scale(partRect.Size.Width, viewBox.Size.Width),
            naturalSize.Height.Scale(partRect.Size.Height, viewBox.Size.Height));
        return new PhysicalRect(partRect.Offset - offset, size);
    }

    private static PhysicalRect FindFittingRect(ComputedStyle style, PhysicalRect rect, ReplacedContent content)
    {
        // Images are in the center of their box by default.
        const float CenterPercentage = 50;
        var size = FindImageSize(style, rect.Size, content);
        var x = StyleLength.CreatePercentage(CenterPercentage);
        var y = x;
        if (style.Effect.ObjectPosition is CssPairValue position)
        {
            x = StyleLength.Create(position.First);
            y = StyleLength.Create(position.Second);
        }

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
