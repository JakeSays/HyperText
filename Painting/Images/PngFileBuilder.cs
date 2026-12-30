using System;
using System.Buffers.Binary;
using System.IO;

namespace HyperText.Painting.Images;

// Builds a PNG file from its blocks.
internal sealed class PngFileBuilder
{
    private static readonly uint[] ChecksumTable = CreateChecksumTable();

    private readonly MemoryStream _stream = new();

    // The bytes at the start of every file
    public static ReadOnlySpan<byte> Signature => [0x89, (byte)'P', (byte)'N', (byte)'G', (byte)'\r', (byte)'\n', 0x1A, (byte)'\n'];

    public PngFileBuilder()
    {
        _stream.Write(Signature);
    }

    public void Add(PngChunkType type, ReadOnlySpan<byte> data)
    {
        Span<byte> number = stackalloc byte[sizeof(uint)];
        BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
        _stream.Write(number);
        BinaryPrimitives.WriteUInt32BigEndian(number, (uint)type);
        _stream.Write(number);
        _stream.Write(data);

        // The checksum covers the type and the data.
        var checksum = UpdateChecksum(UpdateChecksum(uint.MaxValue, number), data);
        BinaryPrimitives.WriteUInt32BigEndian(number, ~checksum);
        _stream.Write(number);
    }

    // Adds a block of another file, together with its length and its checksum.
    public void AddCopy(ReadOnlySpan<byte> chunk)
    {
        _stream.Write(chunk);
    }

    public byte[] Build()
    {
        return _stream.ToArray();
    }

    private static uint UpdateChecksum(uint checksum, ReadOnlySpan<byte> data)
    {
        const int ByteBits = 8;
        foreach (var value in data)
        {
            checksum = ChecksumTable[(byte)checksum ^ value] ^ (checksum >> ByteBits);
        }

        return checksum;
    }

    // The usual CRC with 32 bits, whose lowest bit comes first
    private static uint[] CreateChecksumTable()
    {
        const uint Polynomial = 0xEDB88320;
        const int ByteBits = 8;
        var table = new uint[byte.MaxValue + 1];
        for (var i = 0; i < table.Length; i++)
        {
            var value = (uint)i;
            for (var bit = 0; bit < ByteBits; bit++)
            {
                value = (value & 1) == 0
                    ? value >> 1
                    : (value >> 1) ^ Polynomial;
            }

            table[i] = value;
        }

        return table;
    }
}
