using System;
using System.Buffers.Binary;
using System.Collections.Generic;

namespace HyperText.Fonts.Files;

// Checks a font from a stranger before native code reads it. The rules are the most important ones
// of the "OpenType Sanitizer", which Chrome uses for this purpose. The libraries check the inner
// structure of the other tables themselves.
internal static class FontChecker
{
    private static readonly FontTableKind[] NecessaryTables =
    [
        FontTableKind.MaximumProfile,
        FontTableKind.Header,
        FontTableKind.WindowsMetrics,
        FontTableKind.CharacterMap,
        FontTableKind.HorizontalHeader,
        FontTableKind.HorizontalMetrics,
        FontTableKind.Names,
        FontTableKind.PostScript,
    ];

    private static readonly HashSet<FontTableKind> KnownTables = [.. Enum.GetValues<FontTableKind>()];

    // Removes everything that is not necessary. The result is false if the font is damaged.
    public static bool Prepare(FontTables tables)
    {
        // Removes tables with unknown content, and those for the sizes on screens of the past.
        tables.KeepOnly(KnownTables);
        return Array.TrueForAll(NecessaryTables, tables.Contains)
            && PrepareHeader(tables)
            && FindGlyphCount(tables) is { } glyphCount
            && HasMetrics(tables, FontTableKind.HorizontalHeader, FontTableKind.HorizontalMetrics, glyphCount)
            && PrepareLineMetrics(tables)
            && PrepareOutlines(tables, glyphCount);
    }

    // The number of glyphs, or null if the table is damaged.
    public static int? FindGlyphCount(FontTables tables)
    {
        const uint LargestVersion = 0x0001FFFF;
        const uint SmallestCompleteVersion = 0x00010000;
        const int CompleteSize = 32;
        var table = tables.GetTable(FontTableKind.MaximumProfile);
        var reader = new FontReader(table);
        var version = reader.ReadUInt32();
        int count = reader.ReadUInt16();
        var isValid = !reader.IsDamaged
            && count > 0
            && version <= LargestVersion
            && (version < SmallestCompleteVersion || table.Length >= CompleteSize);
        return isValid
            ? count
            : null;
    }

    private static bool PrepareHeader(FontTables tables)
    {
        const int VersionEnd = 2;
        const int MagicOffset = 12;
        const int FlagsOffset = 16;
        const int UnitsOffset = 18;
        const int BoundsOffset = 36;
        const int PlaceFormatOffset = 50;
        const int Size = 54;
        const uint Magic = 0x5F0F3CF5;
        const int SmallestUnitCount = 16;
        const int LargestUnitCount = 16384;

        // Browsers do not round the size of the text, even if a flag of the font requires it.
        const ushort AllowedFlags = 0x3817;
        var table = tables.GetTable(FontTableKind.Header);
        if (table.Length < Size)
        {
            return false;
        }

        var bounds = new FontReader(table[BoundsOffset..]);
        var left = bounds.ReadInt16();
        var bottom = bounds.ReadInt16();
        var right = bounds.ReadInt16();
        var top = bounds.ReadInt16();
        var isValid = BinaryPrimitives.ReadUInt16BigEndian(table) == 1
            && BinaryPrimitives.ReadUInt32BigEndian(table[MagicOffset..]) == Magic
            && BinaryPrimitives.ReadUInt16BigEndian(table[UnitsOffset..]) is >= SmallestUnitCount and <= LargestUnitCount
            && BinaryPrimitives.ReadUInt16BigEndian(table[PlaceFormatOffset..]) <= 1
            && BinaryPrimitives.ReadUInt16BigEndian(table[(PlaceFormatOffset + VersionEnd)..]) == 0
            && left <= right
            && bottom <= top;
        if (!isValid)
        {
            return false;
        }

        var preparedTable = table[..Size].ToArray();
        var flags = preparedTable.AsSpan(FlagsOffset);
        BinaryPrimitives.WriteUInt16BigEndian(flags, (ushort)(BinaryPrimitives.ReadUInt16BigEndian(flags) & AllowedFlags));
        tables.SetTable(FontTableKind.Header, preparedTable);
        return true;
    }

    // Whether there is a width or height for each glyph. The last glyphs can share their size.
    private static bool HasMetrics(FontTables tables, FontTableKind headerKind, FontTableKind metricsKind, int glyphCount)
    {
        const int CountOffset = 34;
        const int EntrySize = 4;
        const int ShortEntrySize = 2;
        var header = new FontReader(tables.GetTable(headerKind));
        var version = header.ReadUInt16();
        header.Skip(CountOffset - sizeof(ushort));
        int count = header.ReadUInt16();
        var size = (count * EntrySize) + ((glyphCount - count) * ShortEntrySize);
        return !header.IsDamaged
            && version == 1
            && count > 0
            && count <= glyphCount
            && tables.GetTable(metricsKind).Length >= size;
    }

    // Corrects the height of lines. Some fonts contain the part below the baseline with the wrong
    // sign.
    private static bool PrepareLineMetrics(FontTables tables)
    {
        const int HeaderPlace = 4;
        const int WindowsPlace = 68;
        const int WindowsSize = 78;
        const int WeightOffset = 4;
        const int LetterHeightsOffset = 86;
        const int LastVersion = 5;
        const ushort LargestWeight = 1000;
        var header = tables.GetTable(FontTableKind.HorizontalHeader).ToArray();
        var windows = tables.GetTable(FontTableKind.WindowsMetrics).ToArray();
        if (windows.Length < WindowsSize || BinaryPrimitives.ReadUInt16BigEndian(windows) > LastVersion)
        {
            return false;
        }

        CorrectLine(header.AsSpan(HeaderPlace));
        CorrectLine(windows.AsSpan(WindowsPlace));
        var weight = windows.AsSpan(WeightOffset);
        BinaryPrimitives.WriteUInt16BigEndian(weight, ushort.Clamp(BinaryPrimitives.ReadUInt16BigEndian(weight), 1, LargestWeight));
        if (windows.Length >= LetterHeightsOffset + (2 * sizeof(short)))
        {
            // The heights of "x" and of capital letters
            RaiseToZero(windows.AsSpan(LetterHeightsOffset));
            RaiseToZero(windows.AsSpan(LetterHeightsOffset + sizeof(short)));
        }

        tables.SetTable(FontTableKind.HorizontalHeader, header);
        tables.SetTable(FontTableKind.WindowsMetrics, windows);
        return true;
    }

    // Three numbers: the part above the baseline, the one below it as a negative number, and the
    // gap to the next line
    private static void CorrectLine(Span<byte> line)
    {
        RaiseToZero(line);
        var descent = line[sizeof(short)..];
        var depth = Math.Abs((int)BinaryPrimitives.ReadInt16BigEndian(descent));
        BinaryPrimitives.WriteInt16BigEndian(descent, (short)-depth);
        RaiseToZero(line[(2 * sizeof(short))..]);
    }

    private static void RaiseToZero(Span<byte> number)
    {
        BinaryPrimitives.WriteInt16BigEndian(number, short.Max(BinaryPrimitives.ReadInt16BigEndian(number), 0));
    }

    // Finds the outlines, and removes those in another format. The font also works if the sizes for
    // vertical text are missing.
    private static bool PrepareOutlines(FontTables tables, int glyphCount)
    {
        if (!HasMetrics(tables, FontTableKind.VerticalHeader, FontTableKind.VerticalMetrics, glyphCount))
        {
            tables.Remove(FontTableKind.VerticalHeader);
            tables.Remove(FontTableKind.VerticalMetrics);
        }

        if (tables.Contains(FontTableKind.Outlines) && tables.Contains(FontTableKind.OutlinePlaces))
        {
            tables.Remove(FontTableKind.CompactOutlines);
            tables.Remove(FontTableKind.CompactVariableOutlines);
            return HasValidPlaces(tables, glyphCount);
        }

        tables.Remove(FontTableKind.Outlines);
        tables.Remove(FontTableKind.OutlinePlaces);
        return tables.Contains(FontTableKind.CompactOutlines)
            || tables.Contains(FontTableKind.CompactVariableOutlines)
            || (tables.Contains(FontTableKind.ColorBitmaps) && tables.Contains(FontTableKind.ColorBitmapPlaces));
    }

    // Whether each outline starts after the previous one, and all of them are in the table.
    private static bool HasValidPlaces(FontTables tables, int glyphCount)
    {
        const int PlaceFormatOffset = 50;
        var hasLongPlaces = BinaryPrimitives.ReadUInt16BigEndian(tables.GetTable(FontTableKind.Header)[PlaceFormatOffset..]) == 1;
        var reader = new FontReader(tables.GetTable(FontTableKind.OutlinePlaces));
        var last = 0L;
        for (var i = 0; i <= glyphCount; i++)
        {
            var place = hasLongPlaces
                ? reader.ReadUInt32()
                : 2L * reader.ReadUInt16();
            if (place < last)
            {
                return false;
            }

            last = place;
        }

        return !reader.IsDamaged && last <= tables.GetTable(FontTableKind.Outlines).Length;
    }
}
