// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Layers;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Painting.Display;
using HyperText.Painting.Images;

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

        var imageRect = ImagePlaces.Find(style, contentRect, content);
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
        var clip = endsAtContent
            ? BoxClips.FindContentClip(style, rect, fragment.Borders + fragment.Padding)
            : BoxClips.FindOverflowClip(fragment, rect.Offset);
        if (clip is not null)
        {
            list.Save();
            list.Clip(clip);
        }

        list.Add(new ImageStep(image, source, visible, style.HasSharpPixels));
        if (clip is not null)
        {
            list.Restore();
        }
    }
}
