// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Numerics;
using HyperText.Css;
using HyperText.Layout.Geometry;

namespace HyperText.Painting.Boxes;

// One of the nine parts of an image that replaces a border, and its place
internal sealed class BorderImagePiece
{
    // The part of the image, in its own pixels
    public PaintRect Source { get; }

    public PaintRect Destination { get; }

    // The enlargement of the part before it repeats. It does not matter in a direction with the
    // word "stretch".
    public Vector2 Scale { get; }

    public CssValueKeyword RepeatX { get; }

    public CssValueKeyword RepeatY { get; }

    public bool IsRepeated => RepeatX is not CssValueKeyword.Stretch || RepeatY is not CssValueKeyword.Stretch;

    public BorderImagePiece(PaintRect source, PaintRect destination)
        : this(source, destination, Vector2.One, CssValueKeyword.Stretch, CssValueKeyword.Stretch)
    {
    }

    public BorderImagePiece(PaintRect source, PaintRect destination, Vector2 scale, CssValueKeyword repeatX, CssValueKeyword repeatY)
    {
        Source = source;
        Destination = destination;
        Scale = scale;
        RepeatX = repeatX;
        RepeatY = repeatY;
    }
}
