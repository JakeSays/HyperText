// Copyright (C) 2006 Alexander Kellett <lypanov@kde.org>
// Copyright (C) 2009 Google, Inc.
// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Numerics;
using HyperText.Dom.Svg;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Images;
using HyperText.Style;

namespace HyperText.Layout.Svg;

// The element "image" of an SVG image
internal sealed class SvgImage : SvgNode
{
    public SvgAspectRatio AspectRatio { get; }

    // The file, or null if it is missing
    public ContentImage? Image { get; }

    public override PaintRect Place { get; }

    public override PaintRect? FillBounds => Place.IsEmpty
        ? null
        : Place;

    // The content is null if the host has not delivered the file yet.
    public SvgImage(SvgImageElement element, ComputedStyle style, Vector2 viewport, SvgContainer? parent, ReplacedContent? content)
        : base(element, style, viewport, parent)
    {
        AspectRatio = element.AspectRatio;
        Image = content?.Image;
        var origin = Resolve(style.Geometry.X, style.Geometry.Y);
        var size = FindSize(content);
        Place = PaintRect.FromSize(origin.X, origin.Y, size.X, size.Y);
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
