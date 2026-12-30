using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace HyperText.Painting.Fonts.Files;

// Reads the tables of a font file in one of the formats for web pages. The rules for damaged files are those of Chrome.
internal static class FontUnpacker
{
    private const uint CompressedFormat = 0x774F4646;
    private const uint NewCompressedFormat = 0x774F4632;
    private const uint CollectionFormat = 0x74746366;

    // More tables than any font needs
    private const int MaximumTableCount = 4095;

    // The result is null if the file is damaged, or if the tables are larger than allowed.
    public static FontTables? Read(ReadOnlyMemory<byte> file, long maximumSize)
    {
        var reader = new FontReader(file.Span);
        return reader.ReadUInt32() switch
        {
            CompressedFormat => ReadCompressedFile(file, maximumSize),
            NewCompressedFormat => PackedFontReader.Read(file, maximumSize),
            CollectionFormat => ReadCollection(file, maximumSize),
            _ => ReadPlainFile(file, 0, maximumSize),
        };
    }

    // Only the first font of a collection is visible.
    private static FontTables? ReadCollection(ReadOnlyMemory<byte> file, long maximumSize)
    {
        const int CountOffset = 8;
        var reader = new FontReader(file.Span);
        reader.Skip(CountOffset);
        var count = reader.ReadUInt32();
        var start = reader.ReadUInt32();
        return reader.IsDamaged || count == 0 || start > file.Length
            ? null
            : ReadPlainFile(file, (int)start, maximumSize);
    }

    private static FontTables? ReadPlainFile(ReadOnlyMemory<byte> file, int start, long maximumSize)
    {
        const uint UsualVersion = 0x00010000;
        const uint CompactVersion = 0x4F54544F;
        const uint AppleVersion = 0x74727565;
        const uint PostScriptVersion = 0x74797031;

        // Numbers for a binary search
        const int UnusedSize = 6;
        var reader = new FontReader(file.Span[start..]);
        if (reader.ReadUInt32() is not (UsualVersion or CompactVersion or AppleVersion or PostScriptVersion))
        {
            return null;
        }

        int count = reader.ReadUInt16();
        reader.Skip(UnusedSize);
        var entries = new List<Entry>();
        for (var i = 0; i < count && !reader.IsDamaged; i++)
        {
            var kind = (FontTableKind)reader.ReadUInt32();
            reader.Skip(sizeof(uint));
            var place = reader.ReadUInt32();
            var size = reader.ReadUInt32();
            entries.Add(new Entry(kind, place, size, size));
        }

        return reader.IsDamaged
            ? null
            : ReadTables(file, entries, maximumSize);
    }

    // The format "WOFF" compresses each table separately.
    private static FontTables? ReadCompressedFile(ReadOnlyMemory<byte> file, long maximumSize)
    {
        // The size of the unpacked file, its version, and the places of additional information
        const int UnusedSize = 28;
        var reader = new FontReader(file.Span);
        reader.Skip(2 * sizeof(uint));
        var length = reader.ReadUInt32();
        int count = reader.ReadUInt16();
        var reserved = reader.ReadUInt16();
        reader.Skip(UnusedSize);
        if (length != file.Length || reserved != 0)
        {
            return null;
        }

        var entries = new List<Entry>();
        for (var i = 0; i < count && !reader.IsDamaged; i++)
        {
            var kind = (FontTableKind)reader.ReadUInt32();
            var place = reader.ReadUInt32();
            var packedSize = reader.ReadUInt32();
            var size = reader.ReadUInt32();
            reader.Skip(sizeof(uint));
            entries.Add(new Entry(kind, place, packedSize, size));
        }

        return reader.IsDamaged
            ? null
            : ReadTables(file, entries, maximumSize);
    }

    private static FontTables? ReadTables(ReadOnlyMemory<byte> file, List<Entry> entries, long maximumSize)
    {
        if (entries.Count is 0 or > MaximumTableCount || !AreValid(entries, file.Length, maximumSize))
        {
            return null;
        }

        var tables = new FontTables();
        foreach (var entry in entries)
        {
            var content = file.Slice((int)entry.Place, (int)entry.PackedSize);
            if (entry.PackedSize < entry.Size)
            {
                if (Unpack(content.Span, (int)entry.Size) is not { } unpackedContent)
                {
                    return null;
                }

                content = unpackedContent;
            }

            tables.SetTable(entry.Kind, content);
        }

        return tables;
    }

    // Tables must not overlap. Otherwise, a small file could contain a huge number of them.
    private static bool AreValid(List<Entry> entries, long fileLength, long maximumSize)
    {
        var sortedEntries = new List<Entry>(entries);
        sortedEntries.Sort(static (first, second) => first.Place.CompareTo(second.Place));
        var end = 0L;
        var totalSize = 0L;
        foreach (var entry in sortedEntries)
        {
            var isValid = entry.PackedSize > 0
                && entry.PackedSize <= entry.Size
                && entry.Place % sizeof(uint) == 0
                && entry.Place >= end;
            end = (long)entry.Place + entry.PackedSize;
            totalSize += entry.Size;
            if (!isValid || end > fileLength || totalSize > maximumSize)
            {
                return false;
            }
        }

        return true;
    }

    // The result is null if the content does not have exactly this size.
    private static byte[]? Unpack(ReadOnlySpan<byte> content, int size)
    {
        var result = new byte[size];
        using var input = new MemoryStream(content.ToArray());
        using var stream = new ZLibStream(input, CompressionMode.Decompress);
        try
        {
            return stream.ReadAtLeast(result, size, false) == size && stream.ReadByte() < 0
                ? result
                : null;
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    private readonly struct Entry
    {
        public FontTableKind Kind { get; }

        public uint Place { get; }

        // The size in the file
        public uint PackedSize { get; }

        public uint Size { get; }

        public Entry(FontTableKind kind, uint place, uint packedSize, uint size)
        {
            Kind = kind;
            Place = place;
            PackedSize = packedSize;
            Size = size;
        }
    }
}
