// Copyright 2012 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using HyperText.Fonts.Files;
using SkiaSharp;

namespace HyperText.Fonts;

// The numbers of a font file for characters that follow each other from the top to the bottom. All
// of them have the unit of the file. Most fonts only have the widths.
internal sealed class VerticalFontData
{
    private readonly ushort[] _widths = [];
    private readonly ushort[] _heights = [];

    // The space between the start of a character and its visible part
    private readonly short[] _topBearings = [];

    // The distance from the start of a character to its baseline, for the glyphs that differ from
    // the usual one
    private readonly Dictionary<ushort, short>? _origins;
    private readonly short _usualOrigin;

    public int UnitsPerEm { get; } = 1;

    public bool HasHeights => _heights.Length > 0;

    public bool HasTopBearings => _topBearings.Length > 0;

    public bool HasOrigins => _origins is not null;

    public VerticalFontData(SKTypeface typeface)
    {
        UnitsPerEm = Math.Max(typeface.UnitsPerEm, 1);
        _widths = ReadNumbers(ReadTable(typeface, FontTableKind.HorizontalMetrics), ReadCount(typeface, FontTableKind.HorizontalHeader));
        if (_widths.Length == 0)
        {
            return;
        }

        var count = ReadCount(typeface, FontTableKind.VerticalHeader);
        if (count == 0)
        {
            return;
        }

        _origins = ReadOrigins(ReadTable(typeface, FontTableKind.VerticalOrigins), out _usualOrigin);
        var metrics = ReadTable(typeface, FontTableKind.VerticalMetrics);
        _heights = ReadNumbers(metrics, count);

        // The place of the baseline is more exact, so nobody needs the space above the characters
        // then.
        if (HasHeights && !HasOrigins)
        {
            _topBearings = ReadTopBearings(metrics, count);
        }
    }

    // The last value is that of all following glyphs.
    public int GetWidth(uint glyph)
    {
        return _widths.Length == 0
            ? 0
            : _widths[Math.Min(glyph, _widths.Length - 1)];
    }

    public int GetHeight(uint glyph)
    {
        return _heights[Math.Min(glyph, _heights.Length - 1)];
    }

    public int GetTopBearing(uint glyph)
    {
        return _topBearings[Math.Min(glyph, _topBearings.Length - 1)];
    }

    public int GetOrigin(uint glyph)
    {
        return _origins!.TryGetValue((ushort)glyph, out var origin)
            ? origin
            : _usualOrigin;
    }

    private static byte[] ReadTable(SKTypeface typeface, FontTableKind kind)
    {
        return typeface.TryGetTableData((uint)kind, out var table)
            ? table
            : [];
    }

    // The number of glyphs with two values. It is the last field of both headers.
    private static int ReadCount(SKTypeface typeface, FontTableKind header)
    {
        const int CountOffset = 34;
        var table = ReadTable(typeface, header);
        return table.Length < CountOffset + sizeof(ushort)
            ? 0
            : BinaryPrimitives.ReadUInt16BigEndian(table.AsSpan(CountOffset));
    }

    // Reads the first of both values of each glyph. A table that is too short does not count.
    private static ushort[] ReadNumbers(ReadOnlySpan<byte> table, int count)
    {
        const int EntrySize = 4;
        if (table.Length < count * EntrySize)
        {
            return [];
        }

        var numbers = new ushort[count];
        for (var i = 0; i < count; i++)
        {
            numbers[i] = BinaryPrimitives.ReadUInt16BigEndian(table[(i * EntrySize)..]);
        }

        return numbers;
    }

    // Reads the second value of each glyph. For the remaining glyphs, the table only contains this
    // value.
    private static short[] ReadTopBearings(ReadOnlySpan<byte> table, int count)
    {
        const int EntrySize = 4;
        var rest = table[(count * EntrySize)..];
        if (rest.Length % sizeof(short) != 0)
        {
            return [];
        }

        var bearings = new short[count + (rest.Length / sizeof(short))];
        for (var i = 0; i < bearings.Length; i++)
        {
            bearings[i] = i < count
                ? BinaryPrimitives.ReadInt16BigEndian(table[((i * EntrySize) + sizeof(ushort))..])
                : BinaryPrimitives.ReadInt16BigEndian(rest[((i - count) * sizeof(short))..]);
        }

        return bearings;
    }

    // Returns null if the font lacks the table.
    private static Dictionary<ushort, short>? ReadOrigins(ReadOnlySpan<byte> table, out short usualOrigin)
    {
        const int UsualOriginOffset = 4;
        const int CountOffset = 6;
        const int HeaderSize = 8;
        const int EntrySize = 4;
        usualOrigin = 0;
        if (table.Length < HeaderSize)
        {
            return null;
        }

        var count = BinaryPrimitives.ReadUInt16BigEndian(table[CountOffset..]);
        if (table.Length < HeaderSize + (count * EntrySize))
        {
            return null;
        }

        usualOrigin = BinaryPrimitives.ReadInt16BigEndian(table[UsualOriginOffset..]);
        var origins = new Dictionary<ushort, short>(count);
        for (var i = 0; i < count; i++)
        {
            var entry = table[(HeaderSize + (i * EntrySize))..];
            origins[BinaryPrimitives.ReadUInt16BigEndian(entry)] = BinaryPrimitives.ReadInt16BigEndian(entry[sizeof(ushort)..]);
        }

        return origins;
    }
}
