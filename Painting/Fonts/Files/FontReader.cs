using System;
using System.Buffers.Binary;

namespace HyperText.Painting.Fonts.Files;

// Reads the numbers of a font file. After the end of the data, all numbers are 0, and the reader remembers that something was missing.
internal ref struct FontReader
{
    private readonly ReadOnlySpan<byte> _data;

    public int Position { get; private set; }

    public bool IsDamaged { get; private set; }

    public readonly ReadOnlySpan<byte> Rest => _data[Position..];

    public FontReader(ReadOnlySpan<byte> data)
    {
        _data = data;
    }

    public ReadOnlySpan<byte> ReadBytes(long count)
    {
        if (count < 0 || count > _data.Length - Position)
        {
            IsDamaged = true;
            Position = _data.Length;
            return [];
        }

        var bytes = _data.Slice(Position, (int)count);
        Position += (int)count;
        return bytes;
    }

    public void Skip(long count)
    {
        ReadBytes(count);
    }

    public byte ReadByte()
    {
        var bytes = ReadBytes(sizeof(byte));
        return bytes.IsEmpty
            ? (byte)0
            : bytes[0];
    }

    public ushort ReadUInt16()
    {
        var bytes = ReadBytes(sizeof(ushort));
        return bytes.IsEmpty
            ? (ushort)0
            : BinaryPrimitives.ReadUInt16BigEndian(bytes);
    }

    public short ReadInt16()
    {
        return (short)ReadUInt16();
    }

    public uint ReadUInt32()
    {
        var bytes = ReadBytes(sizeof(uint));
        return bytes.IsEmpty
            ? 0
            : BinaryPrimitives.ReadUInt32BigEndian(bytes);
    }

    // A number with 16 bits before and after the point
    public float ReadFixed()
    {
        const float One = 1 << 16;
        return (int)ReadUInt32() / One;
    }
}
