using System;
using System.Buffers;
using System.Text;

namespace HyperText.Parsing;

// The encodings with one byte for each character. The table contains the characters for the bytes
// from 0x80 on.
internal sealed class SingleByteEncoder : CharacterEncoder
{
    private const int FirstIndexByte = 0x80;

    private readonly string _index;

    public SingleByteEncoder(string index)
    {
        _index = index;
    }

    protected override bool EncodeOther(Rune character, IBufferWriter<byte> output)
    {
        // The replacement character marks the unused bytes.
        if (!character.IsBmp || character == Rune.ReplacementChar)
        {
            return false;
        }

        var position = _index.IndexOf((char)character.Value, StringComparison.Ordinal);
        if (position < 0)
        {
            return false;
        }

        Append(output, FirstIndexByte + position);
        return true;
    }
}
