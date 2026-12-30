// Copyright 2012 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using SkiaSharp;

namespace HyperText.Painting.Fonts;

// The sizes of glyphs in a vertical line, for a font with a certain size. If the font file lacks them, a character is as high as a line, and its
// baseline is at the usual place for the letters of a horizontal line.
internal sealed class VerticalGlyphSizes
{
    private const int PartsPerPixel = 1 << 16;

    private readonly VerticalFontData _data;
    private readonly FontFace _face;
    private readonly SKFont _font;
    private readonly float _scale;
    private readonly float _ascent;
    private readonly float _height;

    public VerticalGlyphSizes(FontFace face, SKFont font)
    {
        _data = face.VerticalData;
        _face = face;
        _font = font;
        _scale = font.Size / _data.UnitsPerEm;
        var metrics = font.Metrics;
        var height = RoundedHeight.Create(-metrics.Ascent, metrics.Descent, font.LinearMetrics);
        _ascent = height.Ascent;
        _height = height.Ascent + height.Descent;
    }

    // The distance to the next glyph below, in 65,536ths of a pixel
    public int GetAdvance(uint glyph)
    {
        var height = _data.HasHeights
            ? _data.GetHeight(glyph) * _scale
            : _height;
        return ToParts(height);
    }

    // The distance from the middle of the line to the left edge of the glyph
    public int GetOriginX(uint glyph)
    {
        return ToParts(_data.GetWidth(glyph) * _scale / 2);
    }

    // The distance from the baseline of the glyph up to its start in the line
    public int GetOriginY(uint glyph)
    {
        if (_data.HasOrigins)
        {
            return ToParts(_data.GetOrigin(glyph) * _scale);
        }

        if (!_data.HasTopBearings)
        {
            return ToParts(_ascent);
        }

        var box = _face.FindBoxes(_font, [(ushort)glyph])[0];
        return ToParts((_data.GetTopBearing(glyph) * _scale) - box.Top);
    }

    private static int ToParts(float pixels)
    {
        return (int)(pixels * PartsPerPixel);
    }
}
