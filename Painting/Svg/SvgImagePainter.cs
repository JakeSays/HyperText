// Copyright (C) 2006 Alexander Kellett <lypanov@kde.org>
// Copyright (C) 2009 Google, Inc.
// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Dom.Svg;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Layout.Svg;
using HyperText.Painting.Display;
using HyperText.Painting.Images;

namespace HyperText.Painting.Svg;

// Draws the element "image" of an SVG image.
internal static class SvgImagePainter
{
    // The result is null if nothing is visible.
    public static ImageStep? CreateStep(SvgImage node)
    {
        if (node.Image is not ImageFile file || node.Place.IsEmpty || FindImage(node, file) is not { } image)
        {
            return null;
        }

        var source = new PaintRect(0, 0, image.Width, image.Height);
        var destination = node.Place;
        if (image is BitmapImage)
        {
            SvgViewBoxes.FitImage(node.AspectRatio, ref source, ref destination);
        }

        return new ImageStep(image, source, destination, node.Style.HasSharpPixels);
    }

    private static PaintImage? FindImage(SvgImage node, ImageFile file)
    {
        var style = node.Style;
        var zoom = style.EffectiveZoom;
        var place = node.Place.Size;
        if (node.AspectRatio.Alignment is not SvgAlignment.None || file is not SvgFileView drawing)
        {
            return file.GetImage(place * zoom, zoom, style.IsDark);
        }

        // An SVG file first gets its natural size, and is distorted after that.
        var size = file.CreateContent(1).FindSize(place);
        return size is { X: > 0, Y: > 0 }
            ? drawing.GetImage(size * zoom, place / size, zoom, style.IsDark)
            : null;
    }
}
