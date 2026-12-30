// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Runtime.InteropServices;
using HarfBuzzSharp;
using HyperText.Layout.Formulas;

namespace HyperText.Painting.Fonts.Formulas;

// The table "MATH" of a font at a certain size. It contains the distances in a formula and the larger forms of operators. The package "HarfBuzzSharp"
// contains the functions for it, but only in its native library.
internal sealed partial class FormulaTable
{
    private const string LibraryName = "libHarfBuzzSharp";

    // All known fonts have fewer forms and parts of an operator.
    private const int MaximumRecordCount = 20;

    private const float PartsPerPixel = 1 << 16;
    private const float FullPercentage = 100;

    // The directions of HarfBuzz for operators that become wider or higher
    private const int LeftToRight = 4;
    private const int BottomToTop = 7;

    private const uint ExtenderFlag = 1;

    private readonly Font _font;

    private FormulaTable(Font font)
    {
        _font = font;
    }

    ~FormulaTable()
    {
        _font.Dispose();
    }

    // The result is null for a font that lacks the table.
    public static FormulaTable? Create(FontFace face, float size)
    {
        return face.HasFormulaTable
            ? new FormulaTable(face.CreateShapingFont(size))
            : null;
    }

    public static bool Exists(Face face)
    {
        var result = hb_ot_math_has_data(face.Handle) != 0;
        GC.KeepAlive(face);
        return result;
    }

    // The size in pixels, or a factor for a percentage
    public float GetConstant(FormulaConstant constant)
    {
        var value = hb_ot_math_get_constant(_font.Handle, (int)constant);
        GC.KeepAlive(this);
        var isPercentage = constant is
            FormulaConstant.ScriptPercentScaleDown or
            FormulaConstant.ScriptScriptPercentScaleDown or
            FormulaConstant.RadicalDegreeBottomRaisePercent;
        return isPercentage
            ? value / FullPercentage
            : value / PartsPerPixel;
    }

    // How much the upper part of a glyph leans to the right
    public float GetItalicCorrection(ushort glyph)
    {
        var correction = hb_ot_math_get_glyph_italics_correction(_font.Handle, glyph);
        GC.KeepAlive(this);
        return correction / PartsPerPixel;
    }

    // The larger forms of a glyph in ascending order
    public ushort[] FindForms(ushort glyph, bool isVertical)
    {
        Span<GlyphForm> records = stackalloc GlyphForm[MaximumRecordCount];
        var count = (uint)records.Length;
        hb_ot_math_get_glyph_variants(_font.Handle, glyph, GetDirection(isVertical), 0, ref count, ref MemoryMarshal.GetReference(records));
        GC.KeepAlive(this);
        var forms = new ushort[count];
        for (var i = 0; i < forms.Length; i++)
        {
            forms[i] = (ushort)records[i].Glyph;
        }

        return forms;
    }

    // The parts that an operator of any size can consist of, from the left to the right or from the lower to the upper one. The array is empty if the font
    // lacks them.
    public GlyphAssemblyPart[] FindParts(ushort glyph, bool isVertical, out float italicCorrection)
    {
        Span<GlyphPart> records = stackalloc GlyphPart[MaximumRecordCount];
        var count = (uint)records.Length;
        hb_ot_math_get_glyph_assembly(
            _font.Handle,
            glyph,
            GetDirection(isVertical),
            0,
            ref count,
            ref MemoryMarshal.GetReference(records),
            out var correction);
        GC.KeepAlive(this);
        italicCorrection = correction / PartsPerPixel;
        var parts = new GlyphAssemblyPart[count];
        for (var i = 0; i < parts.Length; i++)
        {
            var record = records[i];
            parts[i] = new GlyphAssemblyPart(
                (ushort)record.Glyph,
                record.StartConnector / PartsPerPixel,
                record.EndConnector / PartsPerPixel,
                record.Length / PartsPerPixel,
                (record.Flags & ExtenderFlag) != 0);
        }

        return parts;
    }

    // How far two neighboring parts have to overlap at least
    public float GetMinimumOverlap(bool isVertical)
    {
        var overlap = hb_ot_math_get_min_connector_overlap(_font.Handle, GetDirection(isVertical));
        GC.KeepAlive(this);
        return overlap / PartsPerPixel;
    }

    private static int GetDirection(bool isVertical)
    {
        return isVertical
            ? BottomToTop
            : LeftToRight;
    }

    [LibraryImport(LibraryName)]
    private static partial int hb_ot_math_has_data(nint face);

    [LibraryImport(LibraryName)]
    private static partial int hb_ot_math_get_constant(nint font, int constant);

    [LibraryImport(LibraryName)]
    private static partial int hb_ot_math_get_glyph_italics_correction(nint font, uint glyph);

    [LibraryImport(LibraryName)]
    private static partial uint hb_ot_math_get_glyph_variants(
        nint font,
        uint glyph,
        int direction,
        uint start,
        ref uint count,
        ref GlyphForm records);

    [LibraryImport(LibraryName)]
    private static partial uint hb_ot_math_get_glyph_assembly(
        nint font,
        uint glyph,
        int direction,
        uint start,
        ref uint count,
        ref GlyphPart records,
        out int italicCorrection);

    [LibraryImport(LibraryName)]
    private static partial int hb_ot_math_get_min_connector_overlap(nint font, int direction);

    // The two structures have the layout of the native ones.
    [StructLayout(LayoutKind.Sequential)]
    private struct GlyphForm
    {
        public uint Glyph;
        public int Advance;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct GlyphPart
    {
        public uint Glyph;
        public int StartConnector;
        public int EndConnector;
        public int Length;
        public uint Flags;
    }
}
