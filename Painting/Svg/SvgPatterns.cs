// Copyright (C) 2006 Nikolas Zimmermann <zimmermann@kde.org>
// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Numerics;
using HyperText.Dom.Svg;
using HyperText.Painting.Display;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Svg;

// Creates the drawings of the element "pattern". Each one is only created once, because a pattern can contain other patterns.
internal sealed class SvgPatterns
{
    private const string UnitsAttribute = "patternUnits";
    private const string ContentUnitsAttribute = "patternContentUnits";
    private const string AspectRatioAttribute = "preserveAspectRatio";

    private readonly SvgScene _scene;
    private readonly Dictionary<(SvgPatternElement Pattern, PaintRect Bounds, bool IsMask), PaintFill?> _fills = [];

    public SvgPatterns(SvgScene scene)
    {
        _scene = scene;
    }

    // The element whose children the pattern displays, or null if there is none. Patterns that refer to each other can share
    // them.
    public static SvgPatternElement? FindContentElement(SvgPatternElement pattern)
    {
        return SvgScene.FindChain(pattern).Find(static element => element.FirstElementChild is not null);
    }

    // The rectangle is that of the shape. The result is null if the pattern does not have an effect, so that another color applies.
    public PaintFill? GetFill(SvgPatternElement pattern, PaintRect bounds, bool isMask)
    {
        var key = (pattern, bounds, isMask);
        if (!_fills.TryGetValue(key, out var fill))
        {
            fill = CreateFill(pattern, bounds, isMask);
            _fills.Add(key, fill);
        }

        return fill;
    }

    private static bool HasAttribute(SvgElement element, string attribute)
    {
        return element.GetAttributeWithNamespace(null, attribute) is not null;
    }

    private static string? FindText(List<SvgPatternElement> chain, string attribute)
    {
        return chain.Find(element => HasAttribute(element, attribute))?.GetAttributeWithNamespace(null, attribute);
    }

    private PaintFill? CreateFill(SvgPatternElement pattern, PaintRect bounds, bool isMask)
    {
        var chain = SvgScene.FindChain(pattern);
        var units = chain.Find(static element => HasAttribute(element, UnitsAttribute))?.PatternUnits ?? SvgUnits.ObjectBoundingBox;
        if (FindContentElement(pattern) is null || (units is SvgUnits.ObjectBoundingBox && bounds.IsEmpty))
        {
            return null;
        }

        var tile = _scene.FindRectangle(
            pattern,
            units,
            bounds,
            FindText(chain, "x"),
            FindText(chain, "y"),
            FindText(chain, "width"),
            FindText(chain, "height"),
            0,
            0);
        if (tile.IsEmpty)
        {
            return null;
        }

        var contentTransform = Matrix3x2.Identity;
        if (chain.Find(static element => element.ViewBox is not null)?.ViewBox is { } viewBox)
        {
            if (SvgViewBoxes.IsEmpty(viewBox))
            {
                return null;
            }

            var aspectRatio = chain.Find(static element => HasAttribute(element, AspectRatioAttribute))?.AspectRatio ?? pattern.AspectRatio;
            contentTransform = SvgViewBoxes.FindTransform(viewBox, aspectRatio, tile.Size);
        }
        else if (chain.Find(static element => HasAttribute(element, ContentUnitsAttribute))?.PatternContentUnits is SvgUnits.ObjectBoundingBox)
        {
            contentTransform = Matrix3x2.CreateScale(bounds.Size);
        }

        var transform = _scene.FindPaintTransform(chain);
        if (!Matrix3x2.Invert(transform, out _))
        {
            return null;
        }

        var list = new DisplayListBuilder(_scene.Limits);
        list.Transform(contentTransform);
        var context = isMask
            ? SvgPaintContext.Mask
            : SvgPaintContext.Default;
        new SvgPainter(list, _scene).DrawChildren(_scene.GetContent(pattern), context);
        return new TransformedFill(new DrawingFill(list.Build(), tile.Size), Matrix3x2.CreateTranslation(tile.TopLeft) * transform);
    }
}
