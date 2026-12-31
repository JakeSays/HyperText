using System;
using System.Buffers;
using System.Text;

namespace HyperText.Dom;

// The character classes of XML 1.0, in its fifth edition. In a name, that one allows many more
// characters than the first four.
internal static class XmlCharacters
{
    private const string WhiteSpaceCharacters = " \t\n\r";

    // The control characters that XML does not allow, the surrogates, and the two last characters
    // of the first plane. Only a surrogate can still be valid, as a half of a pair.
    private static readonly SearchValues<char> DoubtfulCharacters = CreateDoubtfulCharacters();

    public static SearchValues<char> WhiteSpace { get; } = SearchValues.Create(WhiteSpaceCharacters);

    public static bool IsWhiteSpace(char character)
    {
        return character is ' ' or '\t' or '\n' or '\r';
    }

    public static bool IsCharacter(int codePoint)
    {
        return codePoint is '\t' or '\n' or '\r' or >= 0x20 and <= 0xD7FF or >= 0xE000 and <= 0xFFFD or >= 0x10000 and <= 0x10FFFF;
    }

    public static bool IsNameStart(int codePoint)
    {
        return codePoint is ':' or '_' or >= 'A' and <= 'Z' or >= 'a' and <= 'z'
            or >= 0xC0 and <= 0xD6 or >= 0xD8 and <= 0xF6 or >= 0xF8 and <= 0x2FF or >= 0x370 and <= 0x37D or >= 0x37F and <= 0x1FFF
            or 0x200C or 0x200D or >= 0x2070 and <= 0x218F or >= 0x2C00 and <= 0x2FEF or >= 0x3001 and <= 0xD7FF
            or >= 0xF900 and <= 0xFDCF or >= 0xFDF0 and <= 0xFFFD or >= 0x10000 and <= 0xEFFFF;
    }

    // Any character of a name except for the first one.
    public static bool IsNamePart(int codePoint)
    {
        return IsNameStart(codePoint) || codePoint is '-' or '.' or >= '0' and <= '9' or 0xB7 or >= 0x300 and <= 0x36F or 0x203F or 0x2040;
    }

    // The result is 0 if the text does not start with a name.
    public static int GetNameLength(ReadOnlySpan<char> text)
    {
        var status = Rune.DecodeFromUtf16(text, out var first, out var length);
        return status is OperationStatus.Done && IsNameStart(first.Value)
            ? length + GetTokenLength(text[length..])
            : 0;
    }

    // A token consists of the same characters as a name, but any of them can be the first one.
    public static int GetTokenLength(ReadOnlySpan<char> text)
    {
        var length = 0;
        while (length < text.Length)
        {
            // Almost all names consist of ASCII characters.
            if (char.IsAscii(text[length]))
            {
                if (!IsNamePart(text[length]))
                {
                    break;
                }

                length++;
                continue;
            }

            var status = Rune.DecodeFromUtf16(text[length..], out var character, out var characterLength);
            if (status is not OperationStatus.Done || !IsNamePart(character.Value))
            {
                break;
            }

            length += characterLength;
        }

        return length;
    }

    // Whether the whole text is a name.
    public static bool IsName(ReadOnlySpan<char> text)
    {
        return !text.IsEmpty && GetNameLength(text) == text.Length;
    }

    // Finds the first character that XML does not allow, or a single half of a surrogate pair. The
    // result is -1 if everything is valid.
    public static int FindInvalidCharacter(ReadOnlySpan<char> text)
    {
        var position = 0;
        while (true)
        {
            var offset = text[position..].IndexOfAny(DoubtfulCharacters);
            if (offset < 0)
            {
                return -1;
            }

            position += offset;
            if (!char.IsHighSurrogate(text[position]) || position + 1 == text.Length || !char.IsLowSurrogate(text[position + 1]))
            {
                return position;
            }

            position += 2;
        }
    }

    private static SearchValues<char> CreateDoubtfulCharacters()
    {
        var characters = new StringBuilder();
        for (var codeUnit = 0; codeUnit <= char.MaxValue; codeUnit++)
        {
            if (!IsCharacter(codeUnit))
            {
                characters.Append((char)codeUnit);
            }
        }

        return SearchValues.Create(characters.ToString());
    }
}
