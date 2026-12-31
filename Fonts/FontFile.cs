using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Text;
using SkiaSharp;

namespace HyperText.Fonts;

// Reads parts of a font file that Skia does not return.
internal static class FontFile
{
    private const string HeadTable = "head";
    private const string SubstitutionTable = "GSUB";
    private const string PlacementTable = "GPOS";
    private const string MetricsTable = "OS/2";
    private const string ColorBitmapTable = "CBLC";
    private const string ColorShapeTable = "COLR";
    private const int TagSize = 4;
    private const int RecordSize = 16;

    // The place of the flags in the table "head", and the flag for whole sizes
    private const int FlagsOffset = 16;
    private const ushort WholeSizeFlag = 0x0008;

    // The place of the flags for bold and slanted fonts in the table "OS/2"
    private const int StyleFlagsOffset = 62;

    // The lists of small black and white pictures of the letters, for screens of the past
    private static readonly string[] BitmapTables = ["EBLC", "bloc"];

    // The tables with the outlines of letters
    private static readonly string[] OutlineTables = ["glyf", "CFF ", "CFF2"];

    // Whether the font contains colorful pictures.
    public static bool HasColors(SKTypeface typeface)
    {
        return HasTable(typeface, [ColorShapeTable, "CBDT", "sbix", "SVG "]);
    }

    // Whether the colorful pictures are shapes in the newer version of the format, which can have
    // gradients.
    public static bool HasGradients(SKTypeface typeface)
    {
        return typeface.TryGetTableData(ToTag(ColorShapeTable), out var table) && ReadShort(table, 0) > 0;
    }

    // Whether Skia puts the file into a PDF file, and a part of it is enough. Fonts in other
    // formats become drawings there.
    public static bool AllowsSubset(SKTypeface typeface)
    {
        const int PermissionOffset = 8;
        const ushort NoSubsetFlag = 0x0100;
        if (!HasTable(typeface, ["glyf"]) || HasTable(typeface, ["fvar"]))
        {
            return false;
        }

        return !typeface.TryGetTableData(ToTag(MetricsTable), out var table)
            || table.Length < PermissionOffset + sizeof(ushort)
            || (BinaryPrimitives.ReadUInt16BigEndian(table.AsSpan(PermissionOffset)) & NoSubsetFlag) == 0;
    }

    // Whether FreeType rounds the size of the font. This happens if the font demands it, and near
    // the size of pictures of the letters. Old versions of "Courier New" have both.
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

    // Loads the font, but not these parts, because browsers ignore them, and the layout would
    // differ otherwise.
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

    // The size of the colorful pictures in a font that lacks outlines, or null for all other fonts.
    // If there are pictures of several sizes, Skia uses the smallest ones that are large enough.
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

    // The height above and below the baseline for typesetting, in the units of the font. The result
    // is false if the font lacks them.
    public static bool FindTypographicHeight(SKTypeface typeface, out float ascent, out float descent)
    {
        const int AscentOffset = 68;
        const int DescentOffset = 70;
        ascent = 0;
        descent = 0;
        if (!typeface.TryGetTableData(ToTag(MetricsTable), out var table) || table.Length < DescentOffset + 2)
        {
            return false;
        }

        ascent = BinaryPrimitives.ReadInt16BigEndian(table.AsSpan(AscentOffset));
        descent = -BinaryPrimitives.ReadInt16BigEndian(table.AsSpan(DescentOffset));
        return ascent > 0;
    }

    // Whether the font contains small pictures of letters, for screens of the past.
    public static bool HasLetterPictures(SKTypeface typeface)
    {
        return HasTable(typeface, ["EBDT"]);
    }

    // Whether Windows only pretends that the font is bold, although the letters in the file are
    // not.
    public static bool IsBoldSimulated(SKTypeface typeface)
    {
        const int WeightOffset = 4;
        const int BoldThreshold = 600;
        const int BoldFlag = 0x0020;
        return typeface.FontWeight >= BoldThreshold
            && !HasTable(typeface, ["fvar"])
            && typeface.TryGetTableData(ToTag(MetricsTable), out var table)
            && table.Length >= StyleFlagsOffset + sizeof(ushort)
            && ReadShort(table, WeightOffset) < BoldThreshold
            && (ReadShort(table, StyleFlagsOffset) & BoldFlag) == 0;
    }

    // The same for slanted letters
    public static bool IsSlantSimulated(SKTypeface typeface)
    {
        const int ItalicFlag = 0x0001;
        const int ObliqueFlag = 0x0200;
        return typeface.IsItalic
            && !HasTable(typeface, ["fvar"])
            && typeface.TryGetTableData(ToTag(MetricsTable), out var table)
            && table.Length >= StyleFlagsOffset + sizeof(ushort)
            && (ReadShort(table, StyleFlagsOffset) & (ItalicFlag | ObliqueFlag)) == 0;
    }

    // The complete names in all languages, such as "Arial Bold"
    public static List<string> FindFullNames(SKTypeface typeface)
    {
        const string NameTable = "name";
        const int CountOffset = 2;
        const int TextOffset = 4;
        const int ListOffset = 6;
        const int EntrySize = 12;
        const int KindOffset = 6;
        const int LengthOffset = 8;
        const int PlaceOffset = 10;
        const int FullName = 4;
        const int MacPlatform = 1;
        var names = new List<string>();
        if (!typeface.TryGetTableData(ToTag(NameTable), out var table) || table.Length < ListOffset)
        {
            return names;
        }

        var count = Math.Min(ReadShort(table, CountOffset), (table.Length - ListOffset) / EntrySize);
        var texts = ReadShort(table, TextOffset);
        for (var i = 0; i < count; i++)
        {
            var entry = ListOffset + (i * EntrySize);
            var place = texts + ReadShort(table, entry + PlaceOffset);
            var length = ReadShort(table, entry + LengthOffset);
            if (ReadShort(table, entry + KindOffset) == FullName && place + length <= table.Length)
            {
                var encoding = ReadShort(table, entry) == MacPlatform
                    ? Encoding.Latin1
                    : Encoding.BigEndianUnicode;
                names.Add(encoding.GetString(table, place, length));
            }
        }

        return names;
    }

    // Whether the font has forms of letters for a feature such as "smcp" in a script. The language
    // does not matter, as in Chrome.
    public static bool HasFeature(SKTypeface typeface, uint script, string feature)
    {
        const int FeatureListOffset = 6;
        const int EntrySize = 6;
        if (!typeface.TryGetTableData(ToTag(SubstitutionTable), out var table) || FindLanguage(table, script) is not { } language)
        {
            return false;
        }

        // The language contains the numbers of its features.
        const int CountOffset = 4;
        const int NumbersOffset = 6;
        var tag = ToTag(feature);
        var features = ReadShort(table, FeatureListOffset);
        var count = ReadShort(table, language + CountOffset);
        for (var i = 0; i < count; i++)
        {
            var number = ReadShort(table, language + NumbersOffset + (i * sizeof(ushort)));
            var entry = features + sizeof(ushort) + (number * EntrySize);
            if (entry + EntrySize <= table.Length && ReadNumber(table, entry) == tag)
            {
                return true;
            }
        }

        return false;
    }

    // Whether the font has places of letters for a feature such as "halt".
    public static bool HasPlacementFeature(SKTypeface typeface, string feature)
    {
        return HasFeature(typeface, PlacementTable, feature);
    }

    private static bool HasFeature(SKTypeface typeface, string tableName, string feature)
    {
        const int FeatureListOffset = 6;
        const int EntrySize = 6;
        if (!typeface.TryGetTableData(ToTag(tableName), out var table) || table.Length < FeatureListOffset + 2)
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

    // The place of the usual language of a script. As in HarfBuzz, some other scripts replace it if
    // it is missing.
    private static int? FindLanguage(byte[] table, uint script)
    {
        const int ScriptListOffset = 4;
        const int EntrySize = 6;
        const uint LowercaseBit = 0x20000000;
        var list = ReadShort(table, ScriptListOffset);
        var count = ReadShort(table, list);
        uint[] tags = [script | LowercaseBit, ToTag("DFLT"), ToTag("dflt"), ToTag("latn")];
        foreach (var tag in tags)
        {
            for (var i = 0; i < count; i++)
            {
                var entry = list + sizeof(ushort) + (i * EntrySize);
                if (entry + EntrySize > table.Length)
                {
                    break;
                }

                if (ReadNumber(table, entry) == tag)
                {
                    var place = list + ReadShort(table, entry + TagSize);
                    var language = ReadShort(table, place);
                    return language == 0
                        ? null
                        : place + language;
                }
            }
        }

        return null;
    }

    // Zero stands for everything outside of the table.
    private static int ReadShort(byte[] table, int offset)
    {
        return offset + sizeof(ushort) <= table.Length
            ? BinaryPrimitives.ReadUInt16BigEndian(table.AsSpan(offset))
            : 0;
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

    // Finds the entry of a table in the directory of the file. A collection starts with a list of
    // its fonts.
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

    private static int ReadShort(ReadOnlySpan<byte> data, int offset)
    {
        return BinaryPrimitives.ReadUInt16BigEndian(data[offset..]);
    }

    private static uint ReadNumber(ReadOnlySpan<byte> data, int offset)
    {
        return BinaryPrimitives.ReadUInt32BigEndian(data[offset..]);
    }
}
