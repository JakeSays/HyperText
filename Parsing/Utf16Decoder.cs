using System;
using System.Buffers.Binary;

namespace HyperText.Parsing;

internal static class Utf16Decoder
{
    private const int BytesPerUnit = 2;

    public static string Decode(ReadOnlySpan<byte> bytes, bool isBigEndian)
    {
        var output = new CharacterBuffer();
        var unitCount = bytes.Length / BytesPerUnit;
        for (var i = 0; i < unitCount; i++)
        {
            var unit = ReadUnit(bytes, i, isBigEndian);
            var next = i + 1 < unitCount
                ? ReadUnit(bytes, i + 1, isBigEndian)
                : '\0';
            if (char.IsSurrogatePair(unit, next))
            {
                output.Append(unit);
                output.Append(next);
                i++;
                continue;
            }

            // Half of a pair is not a character.
            var character = char.IsSurrogate(unit)
                ? HtmlTokenizer.ReplacementCharacter
                : unit;
            output.Append(character);
        }

        // A single byte at the end is an error, but only one together with half of a pair in front
        // of it.
        var hasSingleByte = bytes.Length % BytesPerUnit != 0;
        var isPairCutOff = unitCount > 0 && char.IsHighSurrogate(ReadUnit(bytes, unitCount - 1, isBigEndian));
        if (hasSingleByte && !isPairCutOff)
        {
            output.Append(HtmlTokenizer.ReplacementCharacter);
        }

        return output.Text.ToString();
    }

    private static char ReadUnit(ReadOnlySpan<byte> bytes, int index, bool isBigEndian)
    {
        var unit = bytes.Slice(index * BytesPerUnit, BytesPerUnit);
        var value = isBigEndian
            ? BinaryPrimitives.ReadUInt16BigEndian(unit)
            : BinaryPrimitives.ReadUInt16LittleEndian(unit);
        return (char)value;
    }
}
