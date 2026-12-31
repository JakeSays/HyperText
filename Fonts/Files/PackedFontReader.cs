// Copyright 2014 Google Inc. All Rights Reserved.
//
// Distributed under MIT license.
// See file LICENSE for detail or copy at https://opensource.org/licenses/MIT
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO.Compression;
using System.Linq;

namespace HyperText.Fonts.Files;

// Reads the format "WOFF2". All tables are compressed together, and those with the outlines have a
// different structure there.
internal static class PackedFontReader
{
    private const uint CollectionFormat = 0x74746366;
    private const FontTableKind Digitals = (FontTableKind)0x44534947;

    // The file contains the number of a frequent table instead of its name.
    private static readonly ImmutableArray<FontTableKind> Kinds = CreateKinds(
        "cmapheadhheahmtxmaxpnameOS/2postcvt fpgmglyflocaprepCFF VORGEBDTEBLCgasphdmxkernLTSHPCLTVDMXvheavmtxBASEGDEFGPOSGSUBEBSCJSTFMATH"
        + "CBDTCBLCCOLRCPALSVG sbixacntavarbdatblocbslncvarfdscfeatfmtxfvargvarhstyjustlcarmortmorxopbdproptrakZapfSilfGlatGlocFeatSill");

    // The result is null if the file is damaged, or if the tables are larger than allowed.
    public static FontTables? Read(ReadOnlyMemory<byte> file, long maximumSize)
    {
        // The size of the unpacked file, which is only a hint
        const int UnpackedSizeSize = 4;

        // The version of the file, and the places of additional information
        const int UnusedSize = 24;
        var reader = new FontReader(file.Span);
        reader.Skip(sizeof(uint));
        var format = reader.ReadUInt32();
        var length = reader.ReadUInt32();
        int count = reader.ReadUInt16();
        reader.Skip(sizeof(ushort) + UnpackedSizeSize);
        var packedSize = reader.ReadUInt32();
        reader.Skip(UnusedSize);
        if (length != file.Length || count == 0 || ReadEntries(ref reader, count) is not { } entries)
        {
            return null;
        }

        var usedEntries = format == CollectionFormat
            ? ReadFirstFont(ref reader, entries)
            : entries;
        var content = reader.ReadBytes(packedSize);
        if (reader.IsDamaged || usedEntries is null || Unpack(content, entries[^1].End, file.Length, maximumSize) is not { } data)
        {
            return null;
        }

        return CreateTables(data, usedEntries);
    }

    private static ImmutableArray<FontTableKind> CreateKinds(string names)
    {
        const int NameLength = 4;
        const int CharacterBits = 8;
        var kinds = ImmutableArray.CreateBuilder<FontTableKind>(names.Length / NameLength);
        foreach (var name in names.Chunk(NameLength))
        {
            var number = 0u;
            foreach (var character in name)
            {
                number = (number << CharacterBits) | character;
            }

            kinds.Add((FontTableKind)number);
        }

        return kinds.MoveToImmutable();
    }

    private static List<Entry>? ReadEntries(ref FontReader reader, int count)
    {
        const int KindMask = 0x3F;
        const int StructureShift = 6;
        var entries = new List<Entry>();
        var place = 0L;
        for (var i = 0; i < count && !reader.IsDamaged; i++)
        {
            var flags = reader.ReadByte();
            var number = flags & KindMask;
            var kind = number == KindMask
                ? (FontTableKind)reader.ReadUInt32()
                : Kinds[number];
            var structure = flags >> StructureShift;

            // Only for the outlines, the number 0 stands for another structure.
            var hasOtherStructure = kind is FontTableKind.Outlines or FontTableKind.OutlinePlaces
                ? structure == 0
                : structure != 0;
            var size = ReadLongNumber(ref reader);
            var packedSize = hasOtherStructure
                ? ReadLongNumber(ref reader)
                : size;
            if (size is null || packedSize is null || (hasOtherStructure && kind is FontTableKind.OutlinePlaces && packedSize != 0))
            {
                return null;
            }

            entries.Add(new Entry(kind, place, packedSize.Value, size.Value, hasOtherStructure));
            place += packedSize.Value;
        }

        return reader.IsDamaged
            ? null
            : entries;
    }

    // Fonts of a collection share their tables. Only the first font is visible.
    private static List<Entry>? ReadFirstFont(ref FontReader reader, List<Entry> entries)
    {
        reader.Skip(sizeof(uint));
        var fontCount = ReadShortNumber(ref reader);
        List<Entry>? firstFont = null;
        for (var i = 0; i < fontCount && !reader.IsDamaged; i++)
        {
            var font = new List<Entry>();
            var count = ReadShortNumber(ref reader);
            reader.Skip(sizeof(uint));
            for (var j = 0; j < count && !reader.IsDamaged; j++)
            {
                var index = ReadShortNumber(ref reader);
                if (index >= entries.Count)
                {
                    return null;
                }

                font.Add(entries[index]);
            }

            firstFont ??= font;
        }

        return firstFont;
    }

    private static byte[]? Unpack(ReadOnlySpan<byte> content, long size, int fileLength, long maximumSize)
    {
        // Among thousands of fonts, 20 was the largest ratio.
        const int MaximumRatio = 100;
        if (size == 0 || size > maximumSize || size / MaximumRatio > fileLength)
        {
            return null;
        }

        var data = new byte[size];
        return BrotliDecoder.TryDecompress(content, data, out var actualSize) && actualSize == size
            ? data
            : null;
    }

    private static FontTables? CreateTables(byte[] data, List<Entry> entries)
    {
        var tables = new FontTables();
        foreach (var entry in entries)
        {
            // A signature is not valid anymore, because the file is not the same.
            if (!entry.HasOtherStructure && entry.Kind is not Digitals)
            {
                tables.SetTable(entry.Kind, data.AsMemory((int)entry.Place, (int)entry.PackedSize));
            }
        }

        var otherEntries = entries.FindAll(static entry => entry.HasOtherStructure);
        if (otherEntries.Count == 0)
        {
            return tables;
        }

        // The width of the letters can depend on their outlines, but not the other way around.
        var outlineEntry = otherEntries.Find(static entry => entry.Kind is FontTableKind.Outlines);
        var placeEntry = otherEntries.Find(static entry => entry.Kind is FontTableKind.OutlinePlaces);
        if (outlineEntry is null || placeEntry is null || PackedOutlineReader.Read(GetContent(data, outlineEntry), placeEntry.Size) is not { } outlines)
        {
            return null;
        }

        tables.SetTable(FontTableKind.Outlines, outlines.Outlines);
        tables.SetTable(FontTableKind.OutlinePlaces, outlines.Places);
        foreach (var entry in otherEntries)
        {
            switch (entry.Kind)
            {
                case FontTableKind.Outlines:
                case FontTableKind.OutlinePlaces:
                    break;
                case FontTableKind.HorizontalMetrics:
                    if (CreateMetrics(GetContent(data, entry), tables, outlines) is not { } metrics)
                    {
                        return null;
                    }

                    tables.SetTable(FontTableKind.HorizontalMetrics, metrics);
                    break;
                default:
                    // The standard does not define another structure for these.
                    return null;
            }
        }

        return tables;
    }

    private static ReadOnlySpan<byte> GetContent(byte[] data, Entry entry)
    {
        return data.AsSpan((int)entry.Place, (int)entry.PackedSize);
    }

    // Creates the table with the widths of the letters and their distances from the left. Usually,
    // the distance is that of the outline.
    private static byte[]? CreateMetrics(ReadOnlySpan<byte> content, FontTables tables, PackedOutlines outlines)
    {
        const int CountOffset = 34;
        const int LacksDistances = 1;
        const int LacksLastDistances = 2;
        const int DistanceSize = sizeof(short);
        var header = new FontReader(tables.GetTable(FontTableKind.HorizontalHeader));
        header.Skip(CountOffset);
        int widthCount = header.ReadUInt16();
        var reader = new FontReader(content);
        var flags = reader.ReadByte();
        var glyphCount = outlines.Lefts.Length;
        if (flags is 0 or > (LacksDistances | LacksLastDistances) || widthCount == 0 || widthCount > glyphCount)
        {
            return null;
        }

        var metrics = new byte[(widthCount * sizeof(ushort)) + (glyphCount * DistanceSize)];
        for (var i = 0; i < widthCount; i++)
        {
            WriteNumber(metrics, i * (sizeof(ushort) + DistanceSize), reader.ReadUInt16());
        }

        for (var i = 0; i < glyphCount; i++)
        {
            var isAfterWidths = i >= widthCount;
            var place = isAfterWidths
                ? (widthCount * sizeof(ushort)) + (i * DistanceSize)
                : (i * (sizeof(ushort) + DistanceSize)) + sizeof(ushort);
            var missingFlag = isAfterWidths
                ? LacksLastDistances
                : LacksDistances;
            var distance = (flags & missingFlag) == 0
                ? reader.ReadUInt16()
                : (ushort)outlines.Lefts[i];
            WriteNumber(metrics, place, distance);
        }

        return reader.IsDamaged
            ? null
            : metrics;
    }

    private static void WriteNumber(byte[] data, int place, ushort number)
    {
        const int ByteBits = 8;
        data[place] = (byte)(number >> ByteBits);
        data[place + 1] = (byte)number;
    }

    // A number with one to three bytes
    public static int ReadShortNumber(ref FontReader reader)
    {
        const int WordCode = 253;
        const int SecondCode = 254;
        const int FirstCode = 255;
        var code = reader.ReadByte();
        return code switch
        {
            WordCode => reader.ReadUInt16(),
            FirstCode => reader.ReadByte() + WordCode,
            SecondCode => reader.ReadByte() + (2 * WordCode),
            _ => code,
        };
    }

    // A number with one to five bytes, of which each contains seven bits. The result is null if the
    // number is not valid.
    private static uint? ReadLongNumber(ref FontReader reader)
    {
        const int MaximumLength = 5;
        const int Bits = 7;
        const int ContinuationFlag = 0x80;
        const uint OverflowMask = 0xFE000000;
        var number = 0u;
        for (var i = 0; i < MaximumLength; i++)
        {
            var part = reader.ReadByte();
            var startsWithZero = i == 0 && part == ContinuationFlag;
            if (startsWithZero || (number & OverflowMask) != 0 || reader.IsDamaged)
            {
                return null;
            }

            number = (number << Bits) | (part & (ContinuationFlag - 1u));
            if ((part & ContinuationFlag) == 0)
            {
                return number;
            }
        }

        return null;
    }

    private sealed class Entry
    {
        public FontTableKind Kind { get; }

        // The place in the unpacked data
        public long Place { get; }

        public uint PackedSize { get; }

        public long End => Place + PackedSize;

        // The size of the finished table
        public uint Size { get; }

        public bool HasOtherStructure { get; }

        public Entry(FontTableKind kind, long place, uint packedSize, uint size, bool hasOtherStructure)
        {
            Kind = kind;
            Place = place;
            PackedSize = packedSize;
            Size = size;
            HasOtherStructure = hasOtherStructure;
        }
    }
}
