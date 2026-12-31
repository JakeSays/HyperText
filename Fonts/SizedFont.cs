// Copyright 2005 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Numerics;
using HarfBuzzSharp;
using HyperText.Layout.Decorations;
using HyperText.Layout.Geometry;
using HyperText.Layout.Text;
using SkiaSharp;
using Buffer = HarfBuzzSharp.Buffer;

namespace HyperText.Fonts;

// A font at a certain size, with all sizes that the layout needs. The rounding is the same as in
// Chromium, because the positions of all lines depend on it.
internal sealed class SizedFont : RunFont
{
    private const int PartsPerPixel = 1 << 16;

    // The height of small letters if the font does not contain it, relative to the ascent
    private const float UsualXHeight = 0.56f;
    private const float SyntheticSkew = -0.25f;

    private readonly FontAdjustment _adjustment;
    private readonly FontRendering _rendering;
    private readonly GlyphSizes _sizes;

    // The fonts for HarfBuzz. Nearly every text only needs the first one.
    private readonly Dictionary<EmojiStyle, ShapingFont> _shapingFonts = [];
    private PunctuationSizes? _punctuation;
    private PunctuationSizes? _uprightPunctuation;

    public FontFace Face { get; }

    public override float Size { get; }

    public override GlyphFont GlyphFont => Face.GetGlyphFont(_adjustment.IsBoldSynthetic, _adjustment.IsSlantSynthetic);

    public SKFont SkiaFont { get; }

    public FontMetrics Metrics { get; }

    // The sizes for lines below, above and through a text
    public DecorationMetrics DecorationMetrics { get; }

    // The height of the letters in whole pixels
    public float Ascent => Metrics.Ascent.ToSingle();

    public ushort SpaceGlyph { get; }

    // The features for all text with the font
    public FeatureSet Features { get; }

    public SizedFont(FontFace face, float size, FontAdjustment adjustment, FeatureSet features, FontRendering rendering)
    {
        _adjustment = adjustment;
        _rendering = rendering;
        Face = face;
        Size = size;
        Features = features.WithFontFeatures(adjustment.Features);
        var skew = adjustment.IsSlantSynthetic
            ? SyntheticSkew
            : 0;
        SkiaFont = new SKFont(face.Typeface, Size, 1, skew)
        {
            Embolden = adjustment.IsBoldSynthetic,
            Hinting = rendering.Hinting,
            LinearMetrics = rendering.HasLinearWidths,
            EmbeddedBitmaps = UsesLetterPictures(face.Typeface),
            Subpixel = true,
            Edging = rendering.UsesColoredEdges
                ? SKFontEdging.SubpixelAntialias
                : SKFontEdging.Antialias,
        };
        _sizes = new GlyphSizes(face, SkiaFont);
        SpaceGlyph = SkiaFont.GetGlyph(' ');
        var metrics = SkiaFont.Metrics;
        Metrics = CreateMetrics(metrics, rendering.HasExactPositions);
        DecorationMetrics = new DecorationMetrics(Metrics, Size, metrics.UnderlinePosition, metrics.UnderlineThickness);
    }

    // The font for HarfBuzz. With another style than "Any", it only contains certain forms of
    // emoji.
    public ShapingFont GetShapingFont(EmojiStyle style)
    {
        if (!_shapingFonts.TryGetValue(style, out var font))
        {
            font = _adjustment.Characters is null && style is EmojiStyle.Any
                ? new ShapingFont(Face, _sizes, Size)
                : new ShapingFont(Face, new GlyphFinder(_sizes, _adjustment.Characters, style, Face.HasColors), Size);
            _shapingFonts.Add(style, font);
        }

        return font;
    }

    // Where the font has the visible parts of punctuation marks. The language never changes,
    // because each style has its own fonts.
    public PunctuationSizes GetPunctuationSizes(bool isUpright, Language language, string languageName)
    {
        return isUpright
            ? _uprightPunctuation ??= new PunctuationSizes(this, true, language, languageName)
            : _punctuation ??= new PunctuationSizes(this, false, language, languageName);
    }

    // Shapes text, but ignores all features, even if a style sheet only allows some of the
    // characters.
    public void ShapeWithAllCharacters(Buffer buffer)
    {
        var font = _adjustment.Characters is null
            ? GetShapingFont(EmojiStyle.Any)
            : new ShapingFont(Face, _sizes, Size);
        font.Shape(buffer, []);
    }

    public bool Contains(int character)
    {
        return _adjustment.Characters?.Contains(character) is not false && SkiaFont.GetGlyph(character) != 0;
    }

    // The same font for the small marks above the characters of another text
    public SizedFont Resize(float size)
    {
        return new SizedFont(Face, size, _adjustment, Features, _rendering);
    }

    // The same settings for another font file, which has to contain the same glyphs. The caller has
    // to dispose the result.
    public SKFont CreateSkiaFont(SKTypeface typeface)
    {
        return new SKFont(typeface, SkiaFont.Size, SkiaFont.ScaleX, SkiaFont.SkewX)
        {
            Embolden = SkiaFont.Embolden,
            Hinting = SkiaFont.Hinting,
            LinearMetrics = SkiaFont.LinearMetrics,
            EmbeddedBitmaps = SkiaFont.EmbeddedBitmaps,
            Subpixel = SkiaFont.Subpixel,
            Edging = SkiaFont.Edging,
        };
    }

    // The distance to the next glyph, in 65,536ths of a pixel
    public int GetAdvance(uint glyph)
    {
        return _sizes.GetAdvance(glyph);
    }

    // The distance to the next glyph below, in 65,536ths of a pixel
    public int GetVerticalAdvance(uint glyph)
    {
        return _sizes.Vertical.GetAdvance(glyph);
    }

    // The middle of the visible area of a glyph
    public Vector2 FindCenter(ushort glyph)
    {
        var box = FindBoxes([glyph])[0];
        return new Vector2(box.MidX, box.MidY);
    }

    // The boxes around the visible parts of glyphs, relative to their places on the baseline
    public SKRect[] FindBoxes(ReadOnlySpan<ushort> glyphs)
    {
        return Face.FindBoxes(SkiaFont, glyphs);
    }

    // Windows displays the small pictures of letters in a font. As in Chrome, these two families
    // are exceptions, because their Latin letters also have outlines, which look better.
    private static bool UsesLetterPictures(SKTypeface typeface)
    {
        return OperatingSystem.IsWindows() && typeface.FamilyName is not ("Calibri" or "Courier New");
    }

    private LineMetrics FindSquare(RoundedHeight fontHeight)
    {
        return FontFile.FindTypographicHeight(Face.Typeface, out var ascent, out var descent) && descent >= 0
            ? FindSquare(ascent, descent)
            : FindSquare(fontHeight.Ascent, fontHeight.Descent);
    }

    // Most fonts are higher or lower than their size, so only the relation of the two parts counts.
    private LineMetrics FindSquare(float ascent, float descent)
    {
        var height = ascent + descent;
        if (height <= 0 || ascent < 0 || ascent > height)
        {
            return default;
        }

        var upperPart = LayoutUnit.Round(ascent * Size / height);
        return new LineMetrics(upperPart, LayoutUnit.Round(Size) - upperPart);
    }

    private FontMetrics CreateMetrics(SKFontMetrics metrics, bool hasExactPositions)
    {
        if (Size == 0)
        {
            return new FontMetrics(LayoutUnit.Zero, LayoutUnit.Zero, LayoutUnit.Zero, default, 0, 0, 0, 0, 0, 0);
        }

        var exactAscent = _adjustment.Ascent * Size ?? -metrics.Ascent;
        var exactDescent = _adjustment.Descent * Size ?? metrics.Descent;
        var height = RoundedHeight.Create(exactAscent, exactDescent, hasExactPositions);
        var lineGap = _adjustment.LineGap * Size ?? metrics.Leading;
        var lineSpacing = height.Ascent + height.Descent + MathF.Round(lineGap, MidpointRounding.AwayFromZero);
        var xHeight = FindXHeight(metrics) is > 0 and var knownHeight
            ? knownHeight
            : height.Ascent * UsualXHeight;
        return new FontMetrics(
            LayoutUnit.FromPixels(height.Ascent),
            LayoutUnit.FromPixels(height.Descent),
            LayoutUnit.FromPixels(lineSpacing),
            FindSquare(height),
            xHeight,
            metrics.CapHeight,
            GetWidth(SpaceGlyph),
            GetWidth(SkiaFont.GetGlyph('0')),
            FindAverageWidth(metrics, xHeight),
            MathF.Round(metrics.XMax - metrics.XMin, MidpointRounding.AwayFromZero));
    }

    // As in Chrome, macOS needs a measurement, because its number also contains the part of the
    // letter below the baseline.
    private float FindXHeight(SKFontMetrics metrics)
    {
        var glyph = SkiaFont.GetGlyph('x');
        if (!OperatingSystem.IsMacOS() || glyph == 0)
        {
            return metrics.XHeight;
        }

        var bounds = new SKRect[1];
        SkiaFont.GetGlyphWidths([glyph], new float[1], bounds);
        return -bounds[0].Top;
    }

    // If a font lacks this number, the width of the letter "x" replaces it.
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
