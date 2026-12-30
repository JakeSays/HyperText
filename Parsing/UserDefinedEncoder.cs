using System.Buffers;
using System.Text;

namespace HyperText.Parsing;

// An encoding for bytes that are not text. Each one from 0x80 on has a private character.
internal sealed class UserDefinedEncoder : CharacterEncoder
{
    private const int FirstIndexByte = 0x80;
    private const int FirstCharacter = 0xF780;
    private const int LastCharacter = 0xF7FF;

    protected override bool EncodeOther(Rune character, IBufferWriter<byte> output)
    {
        if (character.Value is < FirstCharacter or > LastCharacter)
        {
            return false;
        }

        Append(output, FirstIndexByte + character.Value - FirstCharacter);
        return true;
    }
}
