using System;

namespace HyperText.Parsing;

// The base of the decoders for encodings in which ASCII bytes stand for themselves and other
// characters have several bytes. The decoders follow the Encoding Standard. Those of .NET differ
// for thousands of byte sequences.
internal abstract class MultiByteDecoder
{
    private const byte LastAsciiByte = 0x7F;

    public string Decode(ReadOnlySpan<byte> bytes)
    {
        var output = new CharacterBuffer();
        var rest = bytes;
        while (!rest.IsEmpty)
        {
            var asciiLength = rest.IndexOfAnyExceptInRange<byte>(0, LastAsciiByte);
            if (asciiLength < 0)
            {
                output.AppendAscii(rest);
                break;
            }

            output.AppendAscii(rest[..asciiLength]);
            rest = rest[asciiLength..];
            var length = DecodeCharacter(rest, output);
            rest = rest[length..];
        }

        return output.Text.ToString();
    }

    // Appends the character at the start of the bytes, or U+FFFD, and returns the number of bytes
    // that belong to it. The first byte is never an ASCII byte.
    protected abstract int DecodeCharacter(ReadOnlySpan<byte> bytes, CharacterBuffer output);

    protected static int AppendInvalidByte(CharacterBuffer output)
    {
        output.Append(HtmlTokenizer.ReplacementCharacter);
        return 1;
    }

    // An ASCII byte in second place does not belong to the invalid pair. It could be a less-than
    // sign or a quote, and hiding it would change the tree.
    protected static int AppendInvalidPair(byte second, CharacterBuffer output)
    {
        output.Append(HtmlTokenizer.ReplacementCharacter);
        return second <= LastAsciiByte
            ? 1
            : 2;
    }

    // Appends the character for a pair of bytes.
    protected static int AppendPair(EncodingIndex index, int position, byte second, CharacterBuffer output)
    {
        if (!index.Find(position, out var character))
        {
            return AppendInvalidPair(second, output);
        }

        output.Append(character);
        return 2;
    }
}
