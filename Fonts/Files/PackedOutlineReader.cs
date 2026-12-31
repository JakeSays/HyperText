// Copyright 2014 Google Inc. All Rights Reserved.
//
// Distributed under MIT license.
// See file LICENSE for detail or copy at https://opensource.org/licenses/MIT
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Buffers;
using System.Buffers.Binary;
using System.Collections.Generic;

namespace HyperText.Fonts.Files;

// Creates the usual tables for the outlines of glyphs from those in a file in the format "WOFF2".
// There, the numbers for all glyphs are sorted by their meaning, because this is easier to
// compress.
internal ref struct PackedOutlineReader
{
    private const int OverlapFlag = 1;

    // The size of a rectangle with four numbers
    private const int BoundsSize = 8;
    private const ushort CombinedGlyph = 0xFFFF;

    // The parts of the table
    private FontReader _contourCounts;
    private FontReader _pointCounts;
    private FontReader _flags;
    private FontReader _coordinates;
    private FontReader _combinations;
    private FontReader _bounds;
    private FontReader _instructions;

    // A bit for each glyph with overlapping contours, or an empty list
    private readonly ReadOnlySpan<byte> _overlaps;

    // A bit for each glyph whose bounds are in the file, because they are not those of the points
    private readonly ReadOnlySpan<byte> _hasBounds;
    private readonly int _glyphCount;
    private readonly bool _hasLongPlaces;
    private readonly bool _isDamaged;
    private readonly ArrayBufferWriter<byte> _output = new();
    private readonly List<GlyphPoint> _points = [];
    private readonly List<int> _contourEnds = [];

    private PackedOutlineReader(ReadOnlySpan<byte> table)
    {
        const int ByteBits = 8;
        const int GroupBits = 32;
        var reader = new FontReader(table);
        reader.Skip(sizeof(ushort));
        var options = reader.ReadUInt16();
        _glyphCount = reader.ReadUInt16();
        _hasLongPlaces = reader.ReadUInt16() != 0;
        var contourCountSize = reader.ReadUInt32();
        var pointCountSize = reader.ReadUInt32();
        var flagSize = reader.ReadUInt32();
        var coordinateSize = reader.ReadUInt32();
        var combinationSize = reader.ReadUInt32();
        var boundsSize = reader.ReadUInt32();
        var instructionSize = reader.ReadUInt32();
        _contourCounts = new FontReader(reader.ReadBytes(contourCountSize));
        _pointCounts = new FontReader(reader.ReadBytes(pointCountSize));
        _flags = new FontReader(reader.ReadBytes(flagSize));
        _coordinates = new FontReader(reader.ReadBytes(coordinateSize));
        _combinations = new FontReader(reader.ReadBytes(combinationSize));
        _bounds = new FontReader(reader.ReadBytes(boundsSize));
        _instructions = new FontReader(reader.ReadBytes(instructionSize));
        _overlaps = (options & OverlapFlag) == 0
            ? []
            : reader.ReadBytes((_glyphCount + ByteBits - 1) / ByteBits);
        _hasBounds = _bounds.ReadBytes((_glyphCount + GroupBits - 1) / GroupBits * sizeof(uint));
        _isDamaged = reader.IsDamaged || _bounds.IsDamaged;
    }

    // The result is null if the table is damaged. The size is that of the table with the places.
    public static PackedOutlines? Read(ReadOnlySpan<byte> table, uint placeTableSize)
    {
        var reader = new PackedOutlineReader(table);
        var placeSize = reader._hasLongPlaces
            ? sizeof(uint)
            : sizeof(ushort);
        return reader._isDamaged || placeTableSize != (reader._glyphCount + 1) * placeSize
            ? null
            : reader.ReadGlyphs(new byte[placeTableSize], placeSize);
    }

    private PackedOutlines? ReadGlyphs(byte[] places, int placeSize)
    {
        var lefts = new short[_glyphCount];
        for (var i = 0; i < _glyphCount; i++)
        {
            WritePlace(places.AsSpan(i * placeSize));
            var start = _output.WrittenCount;
            var contourCount = _contourCounts.ReadUInt16();
            var hasBounds = IsSet(_hasBounds, i);
            var isValid = contourCount switch
            {
                0 => !hasBounds,
                CombinedGlyph => hasBounds && ReadCombinedGlyph(),
                _ => ReadSimpleGlyph(contourCount, hasBounds, !_overlaps.IsEmpty && IsSet(_overlaps, i)),
            };
            if (!isValid || _contourCounts.IsDamaged)
            {
                return null;
            }

            if (contourCount is not (0 or CombinedGlyph))
            {
                lefts[i] = BinaryPrimitives.ReadInt16BigEndian(_output.WrittenSpan[(start + sizeof(ushort))..]);
            }

            // Every outline starts at a multiple of four.
            while (_output.WrittenCount % sizeof(uint) != 0)
            {
                Write((byte)0);
            }
        }

        WritePlace(places.AsSpan(_glyphCount * placeSize));
        return new PackedOutlines(_output.WrittenSpan.ToArray(), places, lefts);
    }

    private readonly void WritePlace(Span<byte> target)
    {
        var place = _output.WrittenCount;
        if (_hasLongPlaces)
        {
            BinaryPrimitives.WriteUInt32BigEndian(target, (uint)place);
        }
        else
        {
            BinaryPrimitives.WriteUInt16BigEndian(target, (ushort)(place / 2));
        }
    }

    private static bool IsSet(ReadOnlySpan<byte> bits, int index)
    {
        const int ByteBits = 8;
        const int FirstBit = 0x80;
        return (bits[index / ByteBits] & (FirstBit >> (index % ByteBits))) != 0;
    }

    // A glyph that consists of others, such as a letter and its accent
    private bool ReadCombinedGlyph()
    {
        var size = FindCombinationSize(out var hasInstructions);
        var instructionSize = hasInstructions
            ? PackedFontReader.ReadShortNumber(ref _coordinates)
            : 0;
        Write(CombinedGlyph);
        _output.Write(_bounds.ReadBytes(BoundsSize));
        _output.Write(_combinations.ReadBytes(size));
        if (hasInstructions)
        {
            Write((ushort)instructionSize);
            _output.Write(_instructions.ReadBytes(instructionSize));
        }

        return !_bounds.IsDamaged && !_combinations.IsDamaged && !_coordinates.IsDamaged && !_instructions.IsDamaged;
    }

    private readonly int FindCombinationSize(out bool hasInstructions)
    {
        const int WordFlag = 1;
        const int ScaleFlag = 1 << 3;
        const int MoreFlag = 1 << 5;
        const int TwoScalesFlag = 1 << 6;
        const int MatrixFlag = 1 << 7;
        const int InstructionFlag = 1 << 8;
        var reader = new FontReader(_combinations.Rest);
        hasInstructions = false;
        var flags = MoreFlag;
        while ((flags & MoreFlag) != 0)
        {
            flags = reader.ReadUInt16();
            hasInstructions |= (flags & InstructionFlag) != 0;
            var placeSize = (flags & WordFlag) == 0
                ? sizeof(ushort)
                : sizeof(uint);
            reader.Skip(sizeof(ushort) + placeSize);
            if ((flags & ScaleFlag) != 0)
            {
                reader.Skip(sizeof(ushort));
            }
            else if ((flags & TwoScalesFlag) != 0)
            {
                reader.Skip(2 * sizeof(ushort));
            }
            else if ((flags & MatrixFlag) != 0)
            {
                reader.Skip(4 * sizeof(ushort));
            }
        }

        return reader.Position;
    }

    private bool ReadSimpleGlyph(int contourCount, bool hasBounds, bool hasOverlap)
    {
        _contourEnds.Clear();
        var pointCount = 0;
        for (var i = 0; i < contourCount && !_pointCounts.IsDamaged; i++)
        {
            pointCount += PackedFontReader.ReadShortNumber(ref _pointCounts);
            if (pointCount > ushort.MaxValue + 1)
            {
                return false;
            }

            _contourEnds.Add(pointCount - 1);
        }

        if (_pointCounts.IsDamaged || !ReadPoints(pointCount))
        {
            return false;
        }

        var instructionSize = PackedFontReader.ReadShortNumber(ref _coordinates);
        Write((ushort)contourCount);
        if (hasBounds)
        {
            _output.Write(_bounds.ReadBytes(BoundsSize));
        }
        else
        {
            WriteBounds();
        }

        foreach (var end in _contourEnds)
        {
            Write((ushort)end);
        }

        Write((ushort)instructionSize);
        _output.Write(_instructions.ReadBytes(instructionSize));
        WritePoints(hasOverlap);
        return !_coordinates.IsDamaged && !_bounds.IsDamaged && !_instructions.IsDamaged;
    }

    // Each flag contains the number of bits of the two distances from the previous point.
    private bool ReadPoints(int count)
    {
        const int CurveFlag = 0x80;
        _points.Clear();
        var flags = _flags.ReadBytes(count);
        if (_flags.IsDamaged)
        {
            return false;
        }

        var x = 0;
        var y = 0;
        foreach (var flag in flags)
        {
            ReadDistances(flag & ~CurveFlag, out var distanceX, out var distanceY);
            x += distanceX;
            y += distanceY;
            _points.Add(new GlyphPoint(x, y, (flag & CurveFlag) == 0));
        }

        return !_coordinates.IsDamaged;
    }

    private void ReadDistances(int code, out int x, out int y)
    {
        const int FirstHorizontal = 10;
        const int FirstSmall = 20;
        const int FirstMedium = 84;
        const int FirstLarge = 120;
        const int FirstHuge = 124;
        const int HighMask = 0x0E;
        const int HighShift = 7;
        const int HalfByte = 4;
        const int LowMask = 0x0F;
        const int ByteBits = 8;
        const int LevelCount = 12;
        int first = _coordinates.ReadByte();
        switch (code)
        {
            case < FirstHorizontal:
                x = 0;
                y = ApplySign(code, ((code & HighMask) << HighShift) + first);
                break;
            case < FirstSmall:
                x = ApplySign(code, (((code - FirstHorizontal) & HighMask) << HighShift) + first);
                y = 0;
                break;
            case < FirstMedium:
                var small = code - FirstSmall;
                x = ApplySign(code, 1 + (small & 0x30) + (first >> HalfByte));
                y = ApplySign(code >> 1, 1 + ((small & 0x0C) << 2) + (first & LowMask));
                break;
            case < FirstLarge:
                var medium = code - FirstMedium;
                x = ApplySign(code, 1 + ((medium / LevelCount) << ByteBits) + first);
                y = ApplySign(code >> 1, 1 + ((medium % LevelCount / 4) << ByteBits) + _coordinates.ReadByte());
                break;
            case < FirstHuge:
                int second = _coordinates.ReadByte();
                x = ApplySign(code, (first << HalfByte) + (second >> HalfByte));
                y = ApplySign(code >> 1, ((second & LowMask) << ByteBits) + _coordinates.ReadByte());
                break;
            default:
                x = ApplySign(code, (first << ByteBits) + _coordinates.ReadByte());
                y = ApplySign(code >> 1, _coordinates.ReadUInt16());
                break;
        }
    }

    private static int ApplySign(int code, int value)
    {
        return (code & 1) == 0
            ? -value
            : value;
    }

    private readonly void WriteBounds()
    {
        var first = _points.Count == 0
            ? default
            : _points[0];
        var left = first.X;
        var bottom = first.Y;
        var right = first.X;
        var top = first.Y;
        foreach (var point in _points)
        {
            left = Math.Min(left, point.X);
            bottom = Math.Min(bottom, point.Y);
            right = Math.Max(right, point.X);
            top = Math.Max(top, point.Y);
        }

        Write((ushort)left);
        Write((ushort)bottom);
        Write((ushort)right);
        Write((ushort)top);
    }

    // The flags of all points come first, then the horizontal distances, and then the vertical
    // ones.
    private readonly void WritePoints(bool hasOverlap)
    {
        const int OnCurve = 1;
        const int ShortX = 1 << 1;
        const int ShortY = 1 << 2;
        const int SameOrPositiveX = 1 << 4;
        const int SameOrPositiveY = 1 << 5;
        const int Overlap = 1 << 6;
        var lastFlag = -1;
        var repetitionCount = 0;
        for (var i = 0; i < _points.Count; i++)
        {
            var distance = GetDistances(i);
            var flag = FindSizeFlag(distance.X, ShortX, SameOrPositiveX) | FindSizeFlag(distance.Y, ShortY, SameOrPositiveY);
            if (distance.IsOnCurve)
            {
                flag |= OnCurve;
            }

            if (hasOverlap && i == 0)
            {
                flag |= Overlap;
            }

            if (flag == lastFlag && repetitionCount < byte.MaxValue)
            {
                repetitionCount++;
                continue;
            }

            WriteFlag(lastFlag, repetitionCount);
            lastFlag = flag;
            repetitionCount = 0;
        }

        WriteFlag(lastFlag, repetitionCount);
        for (var i = 0; i < _points.Count; i++)
        {
            WriteDistance(GetDistances(i).X);
        }

        for (var i = 0; i < _points.Count; i++)
        {
            WriteDistance(GetDistances(i).Y);
        }

        static int FindSizeFlag(int distance, int shortFlag, int sameFlag)
        {
            return distance switch
            {
                0 => sameFlag,
                > 0 and <= byte.MaxValue => shortFlag | sameFlag,
                < 0 and >= -byte.MaxValue => shortFlag,
                _ => 0,
            };
        }
    }

    // A negative flag stands for the time before the first point.
    private readonly void WriteFlag(int flag, int repetitionCount)
    {
        const int Repeat = 1 << 3;
        if (flag < 0)
        {
            return;
        }

        if (repetitionCount == 0)
        {
            Write((byte)flag);
            return;
        }

        Write((byte)(flag | Repeat));
        Write((byte)repetitionCount);
    }

    private readonly GlyphPoint GetDistances(int index)
    {
        var point = _points[index];
        return index == 0
            ? point
            : new GlyphPoint(point.X - _points[index - 1].X, point.Y - _points[index - 1].Y, point.IsOnCurve);
    }

    private readonly void WriteDistance(int distance)
    {
        switch (Math.Abs(distance))
        {
            case 0:
                break;
            case <= byte.MaxValue and var value:
                Write((byte)value);
                break;
            default:
                Write((ushort)distance);
                break;
        }
    }

    private readonly void Write(byte number)
    {
        _output.GetSpan(1)[0] = number;
        _output.Advance(1);
    }

    private readonly void Write(ushort number)
    {
        BinaryPrimitives.WriteUInt16BigEndian(_output.GetSpan(sizeof(ushort)), number);
        _output.Advance(sizeof(ushort));
    }

    private readonly struct GlyphPoint
    {
        public int X { get; }

        public int Y { get; }

        public bool IsOnCurve { get; }

        public GlyphPoint(int x, int y, bool isOnCurve)
        {
            X = x;
            Y = y;
            IsOnCurve = isOnCurve;
        }
    }
}
