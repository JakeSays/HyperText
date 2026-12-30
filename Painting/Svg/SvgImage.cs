// Copyright (C) 2006 Alexander Kellett <lypanov@kde.org>
// Copyright (C) 2009 Google, Inc.
// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Numerics;
using HyperText.Dom.Svg;
using HyperText.Layout.Boxes;
using HyperText.Layout.Styles;
using HyperText.Painting.Display;
using HyperText.Painting.Geometry;
using HyperText.Painting.Images;
using HyperText.Style;

namespace HyperText.Painting.Svg;

// The element "image" of an SVG image
internal sealed class SvgImage : SvgNode
{
    private readonly SvgAspectRatio _aspectRatio;
    private readonly ImageFile? _file;
    private readonly PaintRect _bounds;

    public override PaintRect? FillBounds => _bounds.IsEmpty
        ? null
        : _bounds;

    public override PaintRect Place => _bounds;

    // The content is null if the host has not delivered the file yet.
    public SvgImage(SvgImageElement element, ComputedStyle style, Vector2 viewport, SvgContainer? parent, ReplacedContent? content)
        : base(element, style, viewport, parent)
    {
        _aspectRatio = element.AspectRatio;
        _file = content?.Image as ImageFile;
        var origin = Resolve(style.Geometry.X, style.Geometry.Y);
        var size = FindSize(content);
        _bounds = PaintRect.FromSize(origin.X, origin.Y, size.X, size.Y);
    }

    // The result is null if nothing is visible.
    public ImageStep? CreateStep()
    {
        if (_file is null || _bounds.IsEmpty)
        {
            return null;
        }

        if (FindImage(_file) is not { } image)
        {
            return null;
        }

        var source = new PaintRect(0, 0, image.Width, image.Height);
        var destination = _bounds;
        if (image is BitmapImage)
        {
            SvgViewBoxes.FitImage(_aspectRatio, ref source, ref destination);
        }

        return new ImageStep(image, source, destination, Style.HasSharpPixels);
    }

    private PaintImage? FindImage(ImageFile file)
    {
        var zoom = Style.EffectiveZoom;
        if (_aspectRatio.Alignment is not SvgAlignment.None || file is not SvgFileView drawing)
        {
            return file.GetImage(_bounds.Size * zoom, zoom, Style.IsDark);
        }

        // An SVG file first gets its natural size, and is distorted after that.
        var size = file.CreateContent(1).FindSize(_bounds.Size);
        return size is { X: > 0, Y: > 0 }
            ? drawing.GetImage(size * zoom, _bounds.Size / size, zoom, Style.IsDark)
            : null;
    }

    private Vector2 FindSize(ReplacedContent? content)
    {
        const float DefaultWidth = 300;
        const float DefaultHeight = 150;
        var box = Style.Box;
        var size = Resolve(box.Width, box.Height);
        var hasWidth = !box.Width.IsAuto && size.X >= 0;
        var hasHeight = !box.Height.IsAuto && size.Y >= 0;
        if ((hasWidth && hasHeight) || content is null or { Image: null })
        {
            return Vector2.Max(size, Vector2.Zero);
        }

        var naturalSize = content.FindSize(new Vector2(DefaultWidth, DefaultHeight));
        if (hasWidth)
        {
            var height = content.HasRatio
                ? content.GetHeight(size.X)
                : naturalSize.Y;
            return new Vector2(size.X, height);
        }

        if (hasHeight)
        {
            var width = content.HasRatio
                ? content.GetWidth(size.Y)
                : naturalSize.X;
            return new Vector2(width, size.Y);
        }

        return naturalSize;
    }
}
