// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Numerics;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Dom.Svg;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Svg;

// Finds the symbols at the corners of a shape, for the properties "marker-start", "marker-mid" and
// "marker-end".
internal static class SvgMarkerPlacer
{
    public static List<SvgMarkerPlace> Find(SvgScene scene, SvgShape shape)
    {
        var places = new List<SvgMarkerPlace>();
        var style = shape.Style.Shape;
        if (!shape.AllowsMarkers || (SvgPaints.IsNone(style.MarkerStart) && SvgPaints.IsNone(style.MarkerMid) && SvgPaints.IsNone(style.MarkerEnd)))
        {
            return places;
        }

        var start = FindMarker(scene, shape, style.MarkerStart);
        var middle = FindMarker(scene, shape, style.MarkerMid);
        var end = FindMarker(scene, shape, style.MarkerEnd);
        if (start is null && middle is null && end is null)
        {
            return places;
        }

        var positions = shape.FindMarkerPositions();
        for (var i = 0; i < positions.Count; i++)
        {
            // The only point of a path counts as its end.
            if (i == positions.Count - 1)
            {
                Add(places, shape, end, positions[i], false);
            }
            else if (i == 0)
            {
                Add(places, shape, start, positions[i], true);
            }
            else
            {
                Add(places, shape, middle, positions[i], false);
            }
        }

        return places;
    }

    // An empty view box hides the symbol.
    private static SvgReference<SvgMarkerElement>? FindMarker(SvgScene scene, SvgShape shape, CssValue value)
    {
        return value is CssUrlValue url
            && scene.References.FindResource<SvgMarkerElement>(shape.Element, url) is { } marker
            && !SvgViewBoxes.IsEmpty(marker.Element.ViewBox)
            ? marker
            : null;
    }

    private static void Add(List<SvgMarkerPlace> places, SvgShape shape, SvgReference<SvgMarkerElement>? reference, SvgMarkerPosition position, bool isStart)
    {
        if (reference is not { Element: var marker, Scene: var scene })
        {
            return;
        }

        const float HalfTurn = 180;
        var content = scene.GetContent(marker);
        var angle = marker.OrientationKind switch
        {
            SvgMarkerOrientation.Angle => (float)marker.OrientationAngle.Degrees,
            SvgMarkerOrientation.Auto => position.Angle,
            SvgMarkerOrientation.AutoStartReverse => isStart
                ? position.Angle + HalfTurn
                : position.Angle,
            _ => throw new InvalidOperationException("The orientation is not defined."),
        };
        var scale = marker.MarkerUnits is SvgMarkerUnits.StrokeWidth
            ? shape.FindMarkerScale()
            : 1;
        var reader = new SvgLengthReader(scene.Styles, marker, content.Style, content.Viewport);
        var center = new Vector2(reader.Read("refX", SvgAxis.Horizontal), reader.Read("refY", SvgAxis.Vertical));
        var transform = Matrix3x2.CreateTranslation(-Vector2.Transform(center, content.Transform))
            * Matrix3x2.CreateScale(scale)
            * Matrix3x2.CreateRotation(float.DegreesToRadians(angle))
            * Matrix3x2.CreateTranslation(position.Point);
        PaintRect? clip = null;
        if (content.Style.Box.OverflowX is CssValueKeyword.Hidden or CssValueKeyword.Clip or CssValueKeyword.Scroll)
        {
            var size = scene.FindMarkerSize(marker);
            clip = new PaintRect(0, 0, size.X, size.Y);
        }

        places.Add(new SvgMarkerPlace(content, scene, transform, clip));
    }
}
