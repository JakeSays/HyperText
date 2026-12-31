using System;

namespace HyperText.Layout.Images.Avif;

// Reads the numbers and boxes in a part of an AVIF file. If the part is too short or contains
// something invalid, all further results are 0. Callers therefore only have to check once at the
// end whether the part is damaged.
internal ref struct BoxReader
{
    private const int BitsPerByte = 8;

    private readonly ReadOnlySpan<byte> _file;
    private readonly int _end;

    // How many bits of the current byte are already used
    private int _usedBits;

    // The place in the file
    public int Position { get; private set; }

    public bool IsDamaged { get; private set; }

    public readonly int RemainingLength => _end - Position;

    // Whether a loop over the content has to continue
    public readonly bool HasMore => !IsDamaged && Position < _end;

    public BoxReader(ReadOnlySpan<byte> file, Range part)
    {
        _file = file;
        var (offset, length) = part.GetOffsetAndLength(file.Length);
        Position = offset;
        _end = offset + length;
    }

    // The content does not follow the rules of the format.
    public void Reject()
    {
        IsDamaged = true;
        Position = _end;
        _usedBits = 0;
    }

    public void RejectIf(bool isInvalid)
    {
        if (isInvalid)
        {
            Reject();
        }
    }

    public uint ReadBits(int count)
    {
        if (count > (RemainingLength * (long)BitsPerByte) - _usedBits)
        {
            Reject();
            return 0;
        }

        var result = 0U;
        for (var i = 0; i < count; i++)
        {
            var bit = (_file[Position] >> (BitsPerByte - 1 - _usedBits)) & 1;
            result = (result << 1) | (uint)bit;
            _usedBits++;
            if (_usedBits == BitsPerByte)
            {
                _usedBits = 0;
                Position++;
            }
        }

        return result;
    }

    public bool ReadFlag()
    {
        return ReadBits(1) == 1;
    }

    // Goes to the next byte unless the current one is still unused.
    public void Align()
    {
        if (_usedBits > 0)
        {
            _usedBits = 0;
            Position++;
        }
    }

    public byte ReadByte()
    {
        return (byte)ReadNumber(sizeof(byte));
    }

    public ushort ReadUInt16()
    {
        return (ushort)ReadNumber(sizeof(ushort));
    }

    public uint ReadUInt32()
    {
        return (uint)ReadNumber(sizeof(uint));
    }

    public ulong ReadUInt64()
    {
        return ReadNumber(sizeof(ulong));
    }

    // Reads a number with this many bytes. Some boxes contain the size of their numbers.
    public ulong ReadNumber(int size)
    {
        if (size > RemainingLength)
        {
            Reject();
            return 0;
        }

        var result = 0UL;
        foreach (var value in _file.Slice(Position, size))
        {
            result = (result << BitsPerByte) | value;
        }

        Position += size;
        return result;
    }

    // Reads a number that consists of a numerator and a denominator.
    public float ReadFraction(bool isSigned)
    {
        var numerator = ReadUInt32();
        var denominator = ReadUInt32();
        RejectIf(denominator == 0);
        if (IsDamaged)
        {
            return 0;
        }

        var exactNumerator = isSigned
            ? (int)numerator
            : (double)numerator;
        return (float)(exactNumerator / denominator);
    }

    public FourCharacterCode ReadCode()
    {
        return (FourCharacterCode)ReadUInt32();
    }

    public readonly bool StartsWith(ReadOnlySpan<byte> text)
    {
        return _file[Position.._end].StartsWith(text);
    }

    public void Skip(int length)
    {
        if (length > RemainingLength)
        {
            Reject();
            return;
        }

        Position += length;
    }

    // Skips a number that has to be 0.
    public void SkipReserved(int size)
    {
        RejectIf(ReadNumber(size) != 0);
    }

    // Many boxes start with the version of their content, followed by some switches.
    public int ReadVersion(out uint flags)
    {
        const int FlagSize = 3;
        var version = ReadByte();
        flags = (uint)ReadNumber(FlagSize);
        return version;
    }

    public uint ReadFirstVersion()
    {
        RejectIf(ReadVersion(out var flags) != 0);
        return flags;
    }

    // Reads the name and the length of a box, and goes on to the next one.
    public FileBox ReadBox()
    {
        const int CustomTypeLength = 16;
        var start = Position;
        var length = (ulong)ReadUInt32();
        var type = ReadCode();
        if (length == 1)
        {
            length = ReadUInt64();
        }

        if (type is FourCharacterCode.CustomType)
        {
            Skip(CustomTypeLength);
        }

        var headerLength = (ulong)(Position - start);
        if (length == 0)
        {
            // The last box of a file does not need a length.
            length = headerLength + (ulong)RemainingLength;
        }

        if (IsDamaged || length < headerLength || length - headerLength > (ulong)RemainingLength)
        {
            Reject();
            return default;
        }

        var content = Position..(Position + (int)(length - headerLength));
        Position = content.End.Value;
        return new FileBox(type, content);
    }

    public readonly BoxReader CreateReader(FileBox box)
    {
        return new BoxReader(_file, box.Content);
    }
}
