using System;
using System.Buffers;
using System.Globalization;
using System.Text;

namespace HyperText.Dom.Addresses;

// Replaces characters that cannot stay as they are in a part of an address. Each part has its own set of characters.
internal sealed class PercentEncoder
{
    private const string FragmentCharacters = " \"<>`";
    private const string QueryCharacters = " \"#<>";
    private const string PathCharacters = QueryCharacters + "?^`{}";
    private const string UserInfoCharacters = PathCharacters + "/:;=@[\\]|";
    private const char FirstPrintableCharacter = ' ';
    private const char LastPrintableCharacter = '~';
    private const int MaximumByteCount = 4;

    private readonly SearchValues<char> _reservedCharacters;

    // Only the characters that are never allowed.
    public static PercentEncoder Controls { get; } = new("");

    public static PercentEncoder Fragment { get; } = new(FragmentCharacters);

    public static PercentEncoder Query { get; } = new(QueryCharacters);

    // For the query of web addresses, in contrast to those with an unknown scheme.
    public static PercentEncoder SpecialQuery { get; } = new(QueryCharacters + "'");

    public static PercentEncoder Path { get; } = new(PathCharacters);

    public static PercentEncoder UserInfo { get; } = new(UserInfoCharacters);

    private PercentEncoder(string reservedCharacters)
    {
        _reservedCharacters = SearchValues.Create(reservedCharacters);
    }

    public void Append(StringBuilder output, Rune character)
    {
        if (IsAllowed(character))
        {
            output.Append((char)character.Value);
            return;
        }

        Span<byte> bytes = stackalloc byte[MaximumByteCount];
        var count = character.EncodeToUtf8(bytes);
        AppendBytes(output, bytes[..count]);
    }

    public string Encode(string text)
    {
        var output = new StringBuilder(text.Length);
        foreach (var character in text.EnumerateRunes())
        {
            Append(output, character);
        }

        return output.ToString();
    }

    // Old pages use their own encoding for queries. A character that it lacks becomes a character reference.
    public string Encode(string text, Encoding encoding)
    {
        if (encoding is UTF8Encoding or UnicodeEncoding)
        {
            return Encode(text);
        }

        var output = new StringBuilder(text.Length);
        foreach (var part in EncodedPart.Split(text, encoding))
        {
            if (part.MissingCharacter is { } character)
            {
                output.Append(CultureInfo.InvariantCulture, $"%26%23{character.Value}%3B");
                continue;
            }

            foreach (var value in part.Bytes)
            {
                AppendByte(output, value);
            }
        }

        return output.ToString();
    }

    public static byte[] Decode(ReadOnlySpan<byte> bytes)
    {
        var output = new ArrayBufferWriter<byte>(bytes.Length + 1);
        for (var i = 0; i < bytes.Length; i++)
        {
            var value = bytes[i];
            if (value is (byte)'%' && i + 2 < bytes.Length && char.IsAsciiHexDigit((char)bytes[i + 1]) && char.IsAsciiHexDigit((char)bytes[i + 2]))
            {
                value = byte.Parse(bytes.Slice(i + 1, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
                i += 2;
            }

            output.GetSpan(1)[0] = value;
            output.Advance(1);
        }

        return output.WrittenSpan.ToArray();
    }

    private static void AppendBytes(StringBuilder output, ReadOnlySpan<byte> bytes)
    {
        foreach (var value in bytes)
        {
            output.Append(CultureInfo.InvariantCulture, $"%{value:X2}");
        }
    }

    private bool IsAllowed(Rune character)
    {
        return character.IsAscii
            && character.Value is >= FirstPrintableCharacter and <= LastPrintableCharacter
            && !_reservedCharacters.Contains((char)character.Value);
    }

    // A part of a character can look like an ASCII character, which then stays as it is.
    private void AppendByte(StringBuilder output, byte value)
    {
        if (IsAllowed(new Rune((char)value)))
        {
            output.Append((char)value);
        }
        else
        {
            AppendBytes(output, [value]);
        }
    }
}
