using System;
using System.Buffers.Binary;
using System.IO;
using System.Text;
using SkiaSharp;

namespace Std.Html.Painting.Fonts;

// Reads parts of a font file that Skia does not tell about.
internal static class FontFile
{
    private const string HeadTable = "head";
    private const string SubstitutionTable = "GSUB";
    private const string ColorBitmapTable = "CBLC";
    private const int TagSize = 4;
    private const int RecordSize = 16;

    // The place of the flags in the table "head", and the flag for whole sizes
    private const int FlagsOffset = 16;
    private const ushort WholeSizeFlag = 0x0008;

    // The lists of small black and white pictures of the letters, for screens of the past
    private static readonly string[] BitmapTables = ["EBLC", "bloc"];

    // The tables with the outlines of letters
    private static readonly string[] OutlineTables = ["glyf", "CFF ", "CFF2"];

    // Whether the font contains colorful pictures.
    public static bool HasColors(SKTypeface typeface)
    {
        return HasTable(typeface, ["COLR", "CBDT", "sbix", "SVG "]);
    }

    // Whether FreeType rounds the size of the font. This happens if the font asks for it, and near the size of pictures of the
    // letters. Old versions of "Courier New" have both.
    public static bool HasWholeSizes(SKTypeface typeface)
    {
        if (!HasTable(typeface, OutlineTables))
        {
            return false;
        }

        var isRequested = typeface.TryGetTableData(ToTag(HeadTable), out var table)
            && table.Length > FlagsOffset + 1
            && (BinaryPrimitives.ReadUInt16BigEndian(table.AsSpan(FlagsOffset)) & WholeSizeFlag) != 0;
        return isRequested || HasTable(typeface, BitmapTables);
    }

    // Loads the font without these parts, because browsers ignore them, and the layout would differ otherwise.
    public static SKTypeface? LoadWithAnySize(string path, int index)
    {
        const string UnknownTable = "none";
        const int PlaceOffset = 8;
        var file = File.ReadAllBytes(path);
        if (FindTable(file, index, HeadTable) is { } head)
        {
            var flags = file.AsSpan((int)ReadNumber(file, head + PlaceOffset) + FlagsOffset);
            BinaryPrimitives.WriteUInt16BigEndian(flags, (ushort)(BinaryPrimitives.ReadUInt16BigEndian(flags) & ~WholeSizeFlag));
        }

        foreach (var name in BitmapTables)
        {
            if (FindTable(file, index, name) is { } record)
            {
                BinaryPrimitives.WriteUInt32BigEndian(file.AsSpan(record), ToTag(UnknownTable));
            }
        }

        using var data = SKData.CreateCopy(file);
        return SKTypeface.FromData(data, index);
    }

    // The size of the colorful pictures in a font that lacks outlines, or null for all other fonts. If there are pictures of
    // several sizes, Skia uses the smallest ones that are large enough.
    public static int? FindPictureSize(SKTypeface typeface, float size)
    {
        const int CountOffset = 4;
        const int ListOffset = 8;
        const int EntrySize = 48;
        const int HeightOffset = 45;
        if (HasTable(typeface, OutlineTables) || !typeface.TryGetTableData(ToTag(ColorBitmapTable), out var table) || table.Length < ListOffset)
        {
            return null;
        }

        int? best = null;
        var count = Math.Min(ReadNumber(table, CountOffset), (uint)(table.Length - ListOffset) / EntrySize);
        for (var i = 0; i < count; i++)
        {
            int height = table[ListOffset + (i * EntrySize) + HeightOffset];
            var isBetter = best < size
                ? height > best
                : height >= size && height < best;
            if (height > 0 && (best is null || isBetter))
            {
                best = height;
            }
        }

        return best;
    }

    // The height above and below the baseline for typesetting, in the units of the font. Returns null if the font lacks them.
    public static (float Ascent, float Descent)? FindTypographicHeight(SKTypeface typeface)
    {
        const string MetricsTable = "OS/2";
        const int AscentOffset = 68;
        const int DescentOffset = 70;
        if (!typeface.TryGetTableData(ToTag(MetricsTable), out var table) || table.Length < DescentOffset + 2)
        {
            return null;
        }

        var ascent = BinaryPrimitives.ReadInt16BigEndian(table.AsSpan(AscentOffset));
        var descent = -BinaryPrimitives.ReadInt16BigEndian(table.AsSpan(DescentOffset));
        return ascent > 0
            ? (ascent, descent)
            : null;
    }

    // Whether the font has forms of letters for a feature such as "smcp".
    public static bool HasFeature(SKTypeface typeface, string feature)
    {
        const int FeatureListOffset = 6;
        const int EntrySize = 6;
        if (!typeface.TryGetTableData(ToTag(SubstitutionTable), out var table) || table.Length < FeatureListOffset + 2)
        {
            return false;
        }

        var list = BinaryPrimitives.ReadUInt16BigEndian(table.AsSpan(FeatureListOffset));
        if (list + 2 > table.Length)
        {
            return false;
        }

        var count = BinaryPrimitives.ReadUInt16BigEndian(table.AsSpan(list));
        var tag = ToTag(feature);
        for (var i = 0; i < count; i++)
        {
            var entry = list + 2 + (i * EntrySize);
            if (entry + EntrySize > table.Length)
            {
                return false;
            }

            if (ReadNumber(table, entry) == tag)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasTable(SKTypeface typeface, string[] names)
    {
        foreach (var name in names)
        {
            if (typeface.GetTableSize(ToTag(name)) > 0)
            {
                return true;
            }
        }

        return false;
    }

    private static uint ToTag(string name)
    {
        return BinaryPrimitives.ReadUInt32BigEndian(Encoding.ASCII.GetBytes(name));
    }

    // Finds the entry of a table in the directory of the file. A collection starts with a list of its fonts.
    private static int? FindTable(ReadOnlySpan<byte> file, int index, string name)
    {
        const string CollectionTag = "ttcf";
        const int CollectionListOffset = 12;
        const int TableCountOffset = 4;
        const int HeaderSize = 12;
        var font = 0;
        if (ReadNumber(file, 0) == ToTag(CollectionTag))
        {
            font = (int)ReadNumber(file, CollectionListOffset + (index * TagSize));
        }

        var count = BinaryPrimitives.ReadUInt16BigEndian(file[(font + TableCountOffset)..]);
        for (var i = 0; i < count; i++)
        {
            var record = font + HeaderSize + (i * RecordSize);
            if (ReadNumber(file, record) == ToTag(name))
            {
                return record;
            }
        }

        return null;
    }

    private static uint ReadNumber(ReadOnlySpan<byte> data, int offset)
    {
        return BinaryPrimitives.ReadUInt32BigEndian(data[offset..]);
    }
}
