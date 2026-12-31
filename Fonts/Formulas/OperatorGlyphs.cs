// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Layout.Formulas;
using HyperText.Layout.Geometry;
using HyperText.Layout.Text;
using SkiaSharp;

namespace HyperText.Fonts.Formulas;

// Everything that a font has for an operator: glyphs with different sizes, and the parts for an
// operator of any size.
internal sealed class OperatorGlyphs
{
    // Chrome does not draw more glyphs than this in a single text.
    private const int MaximumGlyphCount = 1 << 15;

    private readonly SizedFont _font;

    // The text for a PDF file, or null on the screen
    private readonly string? _text;
    private readonly bool _isVertical;
    private readonly bool _isRightToLeft;

    // The usual glyph is the first one.
    private readonly OperatorGlyph[] _glyphs;
    private readonly GlyphAssemblyPart[] _parts = [];

    // The upper edge of each part, relative to its baseline
    private readonly float[] _partTops = [];
    private readonly float _assemblyCorrection;
    private readonly float _minimumOverlap;

    public OperatorGlyphs(SizedFont font, FormulaTable? table, ushort glyph, string? text, bool isVertical, bool isRightToLeft)
    {
        _font = font;
        _text = text;
        _isVertical = isVertical;
        _isRightToLeft = isRightToLeft;
        ushort[] numbers = [glyph, .. table?.FindForms(glyph, isVertical) ?? []];
        var bounds = MeasureBounds(numbers);
        _glyphs = new OperatorGlyph[numbers.Length];
        for (var i = 0; i < numbers.Length; i++)
        {
            _glyphs[i] = new OperatorGlyph(numbers[i], GetWidth(numbers[i]), bounds[i], table?.GetItalicCorrection(numbers[i]) ?? 0);
        }

        if (table is null)
        {
            return;
        }

        _parts = table.FindParts(glyph, isVertical, out _assemblyCorrection);
        _minimumOverlap = table.GetMinimumOverlap(isVertical);
        _partTops = Array.ConvertAll(MeasureBounds(Array.ConvertAll(_parts, static part => part.Glyph)), static part => part.Top);
    }

    // The widths of the narrowest and of the widest form. Zero always counts as well.
    public MinMaxSizes MeasureWidths()
    {
        var sizes = default(MinMaxSizes);
        foreach (var glyph in _glyphs)
        {
            sizes.Encompass(LayoutUnit.FromPixels(glyph.Width));
        }

        foreach (var part in _parts)
        {
            sizes.Encompass(LayoutUnit.FromPixels(GetWidth(part.Glyph)));
        }

        return sizes;
    }

    // Finds the smallest form with at least this size.
    public StretchedSymbol Stretch(float size)
    {
        foreach (var glyph in _glyphs)
        {
            if (MeasureLength(glyph) >= size)
            {
                return CreateSymbol(glyph);
            }
        }

        return Assemble(size) ?? CreateSymbol(_glyphs[^1]);
    }

    private static int ToAdvance(float distance)
    {
        return (int)MathF.Round(distance * ShapedText.AdvancePartsPerPixel);
    }

    private SKRect[] MeasureBounds(ushort[] glyphs)
    {
        var bounds = new SKRect[glyphs.Length];
        _font.SkiaFont.GetGlyphWidths(glyphs, Span<float>.Empty, bounds, null);
        return bounds;
    }

    private float MeasureLength(OperatorGlyph glyph)
    {
        return _isVertical
            ? glyph.Bounds.Height
            : glyph.Bounds.Width;
    }

    private float GetWidth(ushort glyph)
    {
        return _font.GetAdvance(glyph) / (float)ShapedText.AdvancePartsPerPixel;
    }

    private StretchedSymbol CreateSymbol(OperatorGlyph glyph)
    {
        var text = CreateText([new ShapedGlyph(glyph.Number, ToAdvance(glyph.Width), 0, true)], null);
        return new StretchedSymbol(text, glyph.Width, -glyph.Bounds.Top, glyph.Bounds.Bottom, glyph.ItalicCorrection);
    }

    private ShapedText CreateText(ShapedGlyph[] glyphs, GlyphOffset[]? offsets)
    {
        var run = new GlyphRun(_font, _font.Metrics, false, glyphs, offsets, text: _text);
        return new ShapedText(0, _text?.Length ?? 1, _isRightToLeft, [new GlyphPart(run)]);
    }

    // Puts the operator together from its parts. The result is null if the font lacks parts that
    // can be repeated.
    private StretchedSymbol? Assemble(float size)
    {
        var fixedLength = 0f;
        var extenderLength = 0f;
        var fixedCount = 0;
        var extenderCount = 0;
        var maximumOverlap = float.MaxValue;
        for (var i = 0; i < _parts.Length; i++)
        {
            var part = _parts[i];
            if (part.IsExtender)
            {
                extenderCount++;
                extenderLength += part.Length;
            }
            else
            {
                fixedCount++;
                fixedLength += part.Length;
            }

            // The outer edges do not have a neighbor to overlap with.
            if (part.IsExtender || i > 0)
            {
                maximumOverlap = float.Min(maximumOverlap, part.StartConnector);
            }

            if (part.IsExtender || i < _parts.Length - 1)
            {
                maximumOverlap = float.Min(maximumOverlap, part.EndConnector);
            }
        }

        var usedExtenderLength = extenderLength - (_minimumOverlap * extenderCount);
        if (extenderCount == 0 || maximumOverlap < _minimumOverlap || usedExtenderLength <= 0)
        {
            return null;
        }

        var necessaryCount = MathF.Ceiling((size - fixedLength + (_minimumOverlap * (fixedCount - 1))) / usedExtenderLength);
        var possibleCount = (MaximumGlyphCount - fixedCount) / extenderCount;
        var repetitionCount = (int)float.Clamp(necessaryCount, 0, possibleCount);
        var glyphCount = fixedCount + (repetitionCount * extenderCount);
        var length = fixedLength + (repetitionCount * extenderLength);
        var overlap = maximumOverlap;
        if (glyphCount > 1)
        {
            overlap = float.Max(_minimumOverlap, float.Min(overlap, (length - size) / (glyphCount - 1)));
        }

        return PlaceParts(repetitionCount, glyphCount, overlap);
    }

    private StretchedSymbol PlaceParts(int repetitionCount, int glyphCount, float overlap)
    {
        var glyphs = new ShapedGlyph[glyphCount];
        var offsets = _isVertical
            ? new GlyphOffset[glyphCount]
            : null;
        var index = 0;
        var position = 0f;
        for (var i = 0; i < _parts.Length; i++)
        {
            var part = _parts[i];
            var count = part.IsExtender
                ? repetitionCount
                : 1;
            for (var j = 0; j < count; j++)
            {
                var advance = 0;
                if (offsets is null)
                {
                    // The last glyph does not overlap with anything.
                    var usedLength = index == glyphCount - 1
                        ? part.Length
                        : part.Length - overlap;
                    advance = ToAdvance(usedLength);
                }
                else
                {
                    // The parts are above each other, and the lower edge of the first one is on the
                    // baseline.
                    offsets[index] = new GlyphOffset(0, -position - part.Length - _partTops[i]);
                    position += part.Length - overlap;
                }

                glyphs[index] = new ShapedGlyph(part.Glyph, advance, 0, index == 0);
                index++;
            }
        }

        // The font does not contain the width of the whole operator, so that of its visible part
        // counts.
        var text = CreateText(glyphs, offsets);
        var bounds = GlyphInk.FindBounds(text);
        return _isVertical
            ? new StretchedSymbol(text, bounds.Width, bounds.Height, 0, _assemblyCorrection)
            : new StretchedSymbol(text, bounds.Width, -bounds.Top, bounds.Bottom, _assemblyCorrection);
    }
}
