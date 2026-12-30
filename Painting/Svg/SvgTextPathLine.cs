// Copyright (C) 2006 Alexander Kellett <lypanov@kde.org>
// Copyright 2021 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Css.Shapes;
using HyperText.Dom.Svg;
using HyperText.Painting.Geometry;
using HyperText.Painting.Skia;

namespace HyperText.Painting.Svg;

// The path that the text of a "textPath" element follows
internal sealed class SvgTextPathLine : IDisposable
{
    private readonly PathMeasure _measure;
    private readonly bool _isReversed;

    // The distance of the text from the start of the path
    public float StartOffset { get; }

    public float Length => _measure.Length;

    private SvgTextPathLine(PathMeasure measure, float startOffset, bool isReversed)
    {
        _measure = measure;
        StartOffset = startOffset;
        _isReversed = isReversed;
    }

    // The result is null if the path is missing. The letters are not visible then.
    public static SvgTextPathLine? Create(SvgScene scene, SvgTextSpan span)
    {
        var element = (SvgTextPathElement)span.Element;
        var ownPath = PaintPath.Create(SvgPathNormalizer.Normalize(SvgPathSegment.ParseList(span.Element.GetAttributeWithNamespace(null, "path") ?? "")));
        var path = ownPath;
        double? authorLength = null;
        if (ownPath.IsEmpty)
        {
            if (element.FindLinkTarget() is not SvgPathElement target || FindPath(scene, target) is not { IsEmpty: false } targetPath)
            {
                return null;
            }

            path = targetPath;
            authorLength = target.GetAttributeWithNamespace(null, "pathLength") is { } text
                ? SvgValues.ParseNumber(text)
                : null;
        }

        var measure = new PathMeasure(path);
        var offsetText = element.GetAttributeWithNamespace(null, "startOffset");
        var reader = new SvgLengthReader(scene.Styles, element, span.Style, new Vector2(measure.Length));
        var offset = reader.ReadText(offsetText, SvgAxis.Horizontal);

        // Only a percentage relates to the length that the path has on the screen.
        var isPercentage = offsetText?.TrimEnd().EndsWith('%') ?? false;
        if (!isPercentage && authorLength is { } length and >= 0)
        {
            offset *= measure.Length == 0
                ? 0
                : (float)Math.Min(measure.Length / length, float.MaxValue);
        }

        return new SvgTextPathLine(measure, offset, element.Side is SvgTextPathSide.Right);
    }

    public void Dispose()
    {
        _measure.Dispose();
    }

    // Finds a place and the direction of the path there. The result is false for places outside of the path.
    public bool FindPoint(float distance, out Vector2 point, out float angle)
    {
        if (!(distance >= 0 && distance <= Length))
        {
            point = default;
            angle = 0;
            return false;
        }

        const float HalfTurn = 180;
        if (_isReversed)
        {
            point = _measure.GetPoint(Length - distance, out angle);
            angle += HalfTurn;
        }
        else
        {
            point = _measure.GetPoint(distance, out angle);
        }

        return true;
    }

    // The place where a text after the path continues
    public Vector2 GetEnd()
    {
        FindPoint(Length, out var point, out _);
        return point;
    }

    // The transformation of the path applies to its copy here as well.
    private static PaintPath? FindPath(SvgScene scene, SvgPathElement element)
    {
        var style = scene.Styles.GetStyle(element).Style;
        var segments = style.Geometry.D is CssPathValue path
            ? path.Segments
            : ImmutableArray<SvgPathSegment>.Empty;
        var shape = new SvgShape(element, style, scene.FindViewport(element), null, PaintPath.Create(SvgPathNormalizer.Normalize(segments)));
        return shape.Path?.Transform(shape.Transform);
    }
}
