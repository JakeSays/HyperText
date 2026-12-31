using System;
using System.Text;

namespace HyperText.Parsing;

// Turns bytes into text by the rules of the Encoding Standard. Invalid bytes become U+FFFD, and
// nothing fails.
internal static class CharacterEncodingDecoder
{
    private const int FirstIndexByte = 0x80;
    private const char FirstUserDefinedCharacter = '\uF780';

    public static string Decode(CharacterEncoding encoding, ReadOnlySpan<byte> bytes)
    {
        switch (encoding)
        {
            case CharacterEncoding.Utf8:
                return Encoding.UTF8.GetString(bytes);
            case CharacterEncoding.Ibm866:
            case CharacterEncoding.Iso88592:
            case CharacterEncoding.Iso88593:
            case CharacterEncoding.Iso88594:
            case CharacterEncoding.Iso88595:
            case CharacterEncoding.Iso88596:
            case CharacterEncoding.Iso88597:
            case CharacterEncoding.Iso88598:
            case CharacterEncoding.Iso885910:
            case CharacterEncoding.Iso885913:
            case CharacterEncoding.Iso885914:
            case CharacterEncoding.Iso885915:
            case CharacterEncoding.Iso885916:
            case CharacterEncoding.Koi8R:
            case CharacterEncoding.Koi8U:
            case CharacterEncoding.Macintosh:
            case CharacterEncoding.Windows874:
            case CharacterEncoding.Windows1250:
            case CharacterEncoding.Windows1251:
            case CharacterEncoding.Windows1252:
            case CharacterEncoding.Windows1253:
            case CharacterEncoding.Windows1254:
            case CharacterEncoding.Windows1255:
            case CharacterEncoding.Windows1256:
            case CharacterEncoding.Windows1257:
            case CharacterEncoding.Windows1258:
            case CharacterEncoding.XMacCyrillic:
                return DecodeSingleBytes(SingleByteIndexes.GetCharacters(encoding), bytes);
            case CharacterEncoding.Iso88598I:
                // The label once stood for the order in which the text is stored. The characters
                // are the same.
                return DecodeSingleBytes(SingleByteIndexes.GetCharacters(CharacterEncoding.Iso88598), bytes);
            case CharacterEncoding.Gbk:
            case CharacterEncoding.Gb18030:
                return new Gb18030Decoder().Decode(bytes);
            case CharacterEncoding.Big5:
                return new Big5Decoder().Decode(bytes);
            case CharacterEncoding.EucJp:
                return new EucJpDecoder().Decode(bytes);
            case CharacterEncoding.Iso2022Jp:
                return new Iso2022JpDecoder().Decode(bytes);
            case CharacterEncoding.ShiftJis:
                return new ShiftJisDecoder().Decode(bytes);
            case CharacterEncoding.EucKr:
                return new EucKrDecoder().Decode(bytes);
            case CharacterEncoding.Replacement:
                // Browsers do not decode a few encodings that attackers have used to hide markup.
                return bytes.IsEmpty
                    ? ""
                    : "\uFFFD";
            case CharacterEncoding.Utf16BigEndian:
                return Utf16Decoder.Decode(bytes, true);
            case CharacterEncoding.Utf16LittleEndian:
                return Utf16Decoder.Decode(bytes, false);
            case CharacterEncoding.XUserDefined:
                return DecodeUserDefined(bytes);
            default:
                throw new ArgumentOutOfRangeException(nameof(encoding), encoding, "The value is not an encoding.");
        }
    }

    private static string DecodeSingleBytes(string index, ReadOnlySpan<byte> bytes)
    {
        var characters = new char[bytes.Length];
        for (var i = 0; i < bytes.Length; i++)
        {
            var value = bytes[i];
            characters[i] = value < FirstIndexByte
                ? (char)value
                : index[value - FirstIndexByte];
        }

        return new string(characters);
    }

    private static string DecodeUserDefined(ReadOnlySpan<byte> bytes)
    {
        var characters = new char[bytes.Length];
        for (var i = 0; i < bytes.Length; i++)
        {
            var value = bytes[i];
            characters[i] = value < FirstIndexByte
                ? (char)value
                : (char)(FirstUserDefinedCharacter + value - FirstIndexByte);
        }

        return new string(characters);
    }
}
