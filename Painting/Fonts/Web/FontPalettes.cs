using System;
using System.Buffers.Binary;
using System.Collections.Immutable;
using HyperText.Painting.Fonts.Files;

namespace HyperText.Painting.Fonts.Web;

// The lists of colors in a colorful font. Its pictures refer to the colors by their index, so all lists have the same length.
internal sealed class FontPalettes
{
    private const int HeaderSize = 12;

    // The colors of all palettes, each as a number with the order blue, green, red and alpha
    private readonly ImmutableArray<ImmutableArray<uint>> _palettes;

    // Which background each palette is for
    private readonly ImmutableArray<uint> _kinds;

    private FontPalettes(ImmutableArray<ImmutableArray<uint>> palettes, ImmutableArray<uint> kinds)
    {
        _palettes = palettes;
        _kinds = kinds;
    }

    // The result is null if the font does not have a list, or if it is damaged.
    public static FontPalettes? Read(ReadOnlySpan<byte> table)
    {
        const int KindOffsetSize = 4;
        var reader = new FontReader(table);
        var version = reader.ReadUInt16();
        int colorCount = reader.ReadUInt16();
        int paletteCount = reader.ReadUInt16();
        int recordCount = reader.ReadUInt16();
        var recordPlace = reader.ReadUInt32();
        if (reader.IsDamaged || recordPlace > table.Length || (long)recordCount * sizeof(uint) > table.Length - recordPlace)
        {
            return null;
        }

        var records = table.Slice((int)recordPlace, recordCount * sizeof(uint));
        var palettes = ImmutableArray.CreateBuilder<ImmutableArray<uint>>();
        for (var i = 0; i < paletteCount; i++)
        {
            int first = reader.ReadUInt16();
            if (reader.IsDamaged || first + colorCount > recordCount)
            {
                return null;
            }

            var colors = ImmutableArray.CreateBuilder<uint>(colorCount);
            for (var j = first; j < first + colorCount; j++)
            {
                colors.Add(BinaryPrimitives.ReadUInt32BigEndian(records[(j * sizeof(uint))..]));
            }

            palettes.Add(colors.MoveToImmutable());
        }

        if (palettes.Count == 0 || colorCount == 0)
        {
            return null;
        }

        // Only newer fonts tell the background.
        var kindPlace = version == 0 || table.Length < reader.Position + KindOffsetSize
            ? 0
            : reader.ReadUInt32();
        return new FontPalettes(palettes.DrainToImmutable(), ReadKinds(table, kindPlace, paletteCount));
    }

    // Creates the table for a single palette.
    public static byte[] CreateTable(ImmutableArray<uint> colors)
    {
        const int CountOffset = 2;
        const int PaletteCountOffset = 4;
        const int RecordCountOffset = 6;
        const int RecordPlaceOffset = 8;
        const int IndexSize = 4;
        var table = new byte[HeaderSize + IndexSize + (colors.Length * sizeof(uint))];
        BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(CountOffset), (ushort)colors.Length);
        BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(PaletteCountOffset), 1);
        BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(RecordCountOffset), (ushort)colors.Length);
        BinaryPrimitives.WriteUInt32BigEndian(table.AsSpan(RecordPlaceOffset), HeaderSize + IndexSize);
        for (var i = 0; i < colors.Length; i++)
        {
            BinaryPrimitives.WriteUInt32BigEndian(table.AsSpan(HeaderSize + IndexSize + (i * sizeof(uint))), colors[i]);
        }

        return table;
    }

    // The first palette counts if the number does not exist.
    public ImmutableArray<uint> GetColors(int index)
    {
        return index >= 0 && index < _palettes.Length
            ? _palettes[index]
            : _palettes[0];
    }

    // The number of the first palette for a light or a dark background, or null if there is none
    public int? FindForBackground(bool isDark)
    {
        const uint LightKind = 1;
        const uint DarkKind = 2;
        var wish = isDark
            ? DarkKind
            : LightKind;
        for (var i = 0; i < _kinds.Length; i++)
        {
            if ((_kinds[i] & wish) != 0)
            {
                return i;
            }
        }

        return null;
    }

    private static ImmutableArray<uint> ReadKinds(ReadOnlySpan<byte> table, uint place, int count)
    {
        if (place == 0 || place > table.Length || (long)count * sizeof(uint) > table.Length - place)
        {
            return [];
        }

        var kinds = ImmutableArray.CreateBuilder<uint>(count);
        for (var i = 0; i < count; i++)
        {
            kinds.Add(BinaryPrimitives.ReadUInt32BigEndian(table[((int)place + (i * sizeof(uint)))..]));
        }

        return kinds.MoveToImmutable();
    }
}
