// Copyright 2005 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HarfBuzzSharp;
using SkiaSharp;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Text;

namespace Std.Html.Painting.Fonts;

// A font at a certain size, with all sizes that the layout needs. The rounding is the same as in Chromium, because the
// positions of all lines depend on it.
internal sealed class SizedFont
{
    private const int PartsPerPixel = 1 << 16;

    // The height of small letters if the font does not tell it, relative to the ascent
    private const float UsualXHeight = 0.56f;
    private const float SyntheticSkew = -0.25f;

    private static readonly FontFunctions Functions = CreateFunctions();

    private readonly Dictionary<uint, int> _advances = [];

    // The size of the pictures in a font for emoji
    private readonly int? _pictureSize;

    public FontFace Face { get; }

    public float Size { get; }

    public SKFont SkiaFont { get; }

    public Font ShapingFont { get; }

    public FontMetrics Metrics { get; }

    // The place and the thickness of a line below the text, or null if the font does not tell them.
    public float? UnderlinePosition { get; }

    public float? UnderlineThickness { get; }

    // The height of the letters in whole pixels
    public float Ascent => Metrics.Ascent.ToSingle();

    // The part below the baseline of a box with the size of the font
    public LayoutUnit EmDescent { get; }

    public ushort SpaceGlyph { get; }

    public SizedFont(FontFace face, float size, bool isBoldSynthetic, bool isSlantSynthetic, FontRendering rendering)
    {
        Face = face;
        Size = size;
        SkiaFont = new SKFont(face.Typeface, size, 1, isSlantSynthetic ? SyntheticSkew : 0)
        {
            Embolden = isBoldSynthetic,
            Hinting = rendering.Hinting,
            LinearMetrics = rendering.HasExactPositions,
            Subpixel = true,
            Edging = rendering.UsesColoredEdges
                ? SKFontEdging.SubpixelAntialias
                : SKFontEdging.Antialias,
        };
        _pictureSize = FontFile.FindPictureSize(face.Typeface, size);
        using var openTypeFont = face.CreateShapingFont(size);
        ShapingFont = new Font(openTypeFont);
        ShapingFont.SetFontFunctions(Functions, this);
        SpaceGlyph = SkiaFont.GetGlyph(' ');
        var metrics = SkiaFont.Metrics;
        UnderlinePosition = metrics.UnderlinePosition;
        UnderlineThickness = metrics.UnderlineThickness;
        Metrics = CreateMetrics(metrics, rendering.HasExactPositions);
        EmDescent = FindEmDescent();
    }

    public bool Contains(int character)
    {
        return SkiaFont.GetGlyph(character) != 0;
    }

    // The distance to the next glyph, in 65,536ths of a pixel
    public int GetAdvance(uint glyph)
    {
        if (_advances.TryGetValue(glyph, out var advance))
        {
            return advance;
        }

        var glyphs = (ReadOnlySpan<ushort>)[(ushort)glyph];
        var widths = (Span<float>)[0];
        if (_pictureSize is { } pictureSize)
        {
            // Skia rounds the sizes of smaller pictures too early.
            using var font = new SKFont(Face.Typeface, pictureSize);
            font.GetGlyphWidths(glyphs, widths, [], null);
            widths[0] *= Size / pictureSize;
        }
        else
        {
            SkiaFont.GetGlyphWidths(glyphs, widths, [], null);
        }

        advance = (int)(widths[0] * PartsPerPixel);
        _advances.Add(glyph, advance);
        return advance;
    }

    private static FontFunctions CreateFunctions()
    {
        // The parent font does everything else.
        var functions = new FontFunctions();
        functions.SetHorizontalGlyphAdvanceDelegate(static (_, data, glyph) => ((SizedFont)data).GetAdvance(glyph), null);
        functions.MakeImmutable();
        return functions;
    }

    // Most fonts are higher or lower than their size, so only the relation of the two parts counts.
    private LayoutUnit FindEmDescent()
    {
        var (ascent, descent) = FontFile.FindTypographicHeight(Face.Typeface) ?? (Ascent, Metrics.Descent.ToSingle());
        var height = ascent + descent;
        return height > 0 && ascent <= height
            ? LayoutUnit.Round(Size) - LayoutUnit.Round(ascent * Size / height)
            : LayoutUnit.Zero;
    }

    private FontMetrics CreateMetrics(SKFontMetrics metrics, bool hasExactPositions)
    {
        if (Size == 0)
        {
            return new FontMetrics(LayoutUnit.Zero, LayoutUnit.Zero, LayoutUnit.Zero, 0, 0, 0, 0, 0);
        }

        var ascent = MathF.Floor(0.5f - metrics.Ascent);
        var descent = MathF.Floor(metrics.Descent + 0.5f);

        // Without this, the lower edge of letters could be cut off.
        if (hasExactPositions && !OperatingSystem.IsWindows() && !OperatingSystem.IsMacOS() && descent < metrics.Descent && ascent >= 1)
        {
            descent++;
            ascent--;
        }

        var lineSpacing = ascent + descent + MathF.Round(metrics.Leading, MidpointRounding.AwayFromZero);
        var xHeight = metrics.XHeight == 0
            ? ascent * UsualXHeight
            : metrics.XHeight;
        return new FontMetrics(
            LayoutUnit.FromPixels(ascent),
            LayoutUnit.FromPixels(descent),
            LayoutUnit.FromPixels(lineSpacing),
            xHeight,
            GetWidth(SpaceGlyph),
            GetWidth(SkiaFont.GetGlyph('0')),
            FindAverageWidth(metrics, xHeight),
            MathF.Round(metrics.XMax - metrics.XMin, MidpointRounding.AwayFromZero));
    }

    // A font without this number uses the width of the letter "x" instead.
    private float FindAverageWidth(SKFontMetrics metrics, float xHeight)
    {
        if (metrics.AverageCharacterWidth != 0)
        {
            return metrics.AverageCharacterWidth;
        }

        var glyph = SkiaFont.GetGlyph('x');
        return glyph == 0
            ? xHeight
            : GetWidth(glyph);
    }

    private float GetWidth(ushort glyph)
    {
        return GetAdvance(glyph) / (float)PartsPerPixel;
    }
}
