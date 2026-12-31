// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Numerics;
using HyperText.Fonts.Glyphs;
using HyperText.Layout.Formulas;
using HyperText.Layout.Geometry;
using HyperText.Painting.Display;

namespace HyperText.Painting.Formulas;

// Draws the lines of fractions and roots, and the large operators.
internal static class FormulaPainter
{
    public static void Draw(DisplayListBuilder list, FormulaParts parts, PhysicalOffset offset, PaintColor color)
    {
        if (color.IsTransparent)
        {
            return;
        }

        var fill = new SolidFill(color);
        if (parts.Symbol is { } symbol)
        {
            var origin = offset + parts.SymbolOrigin;
            foreach (var glyphs in GlyphBlock.GetBlocks(symbol))
            {
                list.Add(new GlyphStep(glyphs, new Vector2(origin.Left.ToSingle(), origin.Top.ToSingle()), fill, 1, null, 0));
            }
        }

        if (parts.FindBar(offset) is { } bar)
        {
            list.Fill(bar, fill, default);
        }
    }
}
