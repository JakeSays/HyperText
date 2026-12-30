using System;
using System.Buffers.Binary;
using System.Collections.Generic;

namespace HyperText.Painting.Fonts.Files;

// The tables of a font, independent of the format of the file that contained them
internal sealed class FontTables
{
    private const int HeaderSize = 12;
    private const int EntrySize = 16;

    // The place of the checksum in the table "head"
    private const int ChecksumOffset = 8;

    private readonly SortedDictionary<FontTableKind, ReadOnlyMemory<byte>> _tables = [];

    // The copy has a list of its own, but the content of the tables is the same.
    public FontTables Clone()
    {
        var copy = new FontTables();
        foreach (var (kind, table) in _tables)
        {
            copy._tables.Add(kind, table);
        }

        return copy;
    }

    public bool Contains(FontTableKind kind)
    {
        return _tables.ContainsKey(kind);
    }

    // The content of a table, or an empty one if the font lacks it
    public ReadOnlySpan<byte> GetTable(FontTableKind kind)
    {
        return _tables.TryGetValue(kind, out var table)
            ? table.Span
            : [];
    }

    // Adds a table or replaces the one that is there.
    public void SetTable(FontTableKind kind, ReadOnlyMemory<byte> table)
    {
        _tables[kind] = table;
    }

    public void Remove(FontTableKind kind)
    {
        _tables.Remove(kind);
    }

    // Removes all tables that are not in the list.
    public void KeepOnly(HashSet<FontTableKind> kinds)
    {
        foreach (var kind in new List<FontTableKind>(_tables.Keys))
        {
            if (!kinds.Contains(kind))
            {
                _tables.Remove(kind);
            }
        }
    }

    // Creates a file in the simplest format, which all libraries know.
    public byte[] CreateFile()
    {
        var size = HeaderSize + (_tables.Count * EntrySize);
        foreach (var table in _tables.Values)
        {
            size += Align(table.Length);
        }

        var file = new byte[size];
        WriteHeader(file);
        var entry = HeaderSize;
        var place = HeaderSize + (_tables.Count * EntrySize);
        var headerPlace = 0;
        foreach (var (kind, table) in _tables)
        {
            var content = file.AsSpan(place, Align(table.Length));
            table.Span.CopyTo(content);
            if (kind is FontTableKind.Header)
            {
                headerPlace = place;
                content.Slice(ChecksumOffset, sizeof(uint)).Clear();
            }

            WriteNumber(file, entry, (uint)kind);
            WriteNumber(file, entry + sizeof(uint), FindSum(content));
            WriteNumber(file, entry + (2 * sizeof(uint)), (uint)place);
            WriteNumber(file, entry + (3 * sizeof(uint)), (uint)table.Length);
            entry += EntrySize;
            place += content.Length;
        }

        if (headerPlace > 0)
        {
            // With this number, the sum of the whole file always is the same.
            const uint ExpectedSum = 0xB1B0AFBA;
            WriteNumber(file, headerPlace + ChecksumOffset, ExpectedSum - FindSum(file));
        }

        return file;
    }

    private void WriteHeader(Span<byte> file)
    {
        // The numbers after the count help old programs with a binary search.
        const uint CompactVersion = 0x4F54544F;
        const uint UsualVersion = 0x00010000;
        var isCompact = !Contains(FontTableKind.Outlines)
            && (Contains(FontTableKind.CompactOutlines) || Contains(FontTableKind.CompactVariableOutlines));
        var version = isCompact
            ? CompactVersion
            : UsualVersion;
        WriteNumber(file, 0, version);
        var count = _tables.Count;
        var levelCount = int.Log2(Math.Max(count, 1));
        var searchedSize = (1 << levelCount) * EntrySize;
        var numbers = file[sizeof(uint)..];
        BinaryPrimitives.WriteUInt16BigEndian(numbers, (ushort)count);
        BinaryPrimitives.WriteUInt16BigEndian(numbers[2..], (ushort)searchedSize);
        BinaryPrimitives.WriteUInt16BigEndian(numbers[4..], (ushort)levelCount);
        BinaryPrimitives.WriteUInt16BigEndian(numbers[6..], (ushort)((count * EntrySize) - searchedSize));
    }

    private static int Align(int size)
    {
        return (size + sizeof(uint) - 1) / sizeof(uint) * sizeof(uint);
    }

    private static uint FindSum(ReadOnlySpan<byte> data)
    {
        var sum = 0u;
        for (var i = 0; i < data.Length; i += sizeof(uint))
        {
            sum += BinaryPrimitives.ReadUInt32BigEndian(data[i..]);
        }

        return sum;
    }

    private static void WriteNumber(Span<byte> file, int place, uint number)
    {
        BinaryPrimitives.WriteUInt32BigEndian(file[place..], number);
    }
}
