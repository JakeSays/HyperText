using System;
using System.Buffers;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Text;

namespace HyperText.Dom;

// Reads the data of a processing instruction as XML attributes, such as name="a" in <?marker
// name="a">. The rules are those of XML, which are strict: a single mistake makes all attributes of
// the instruction invalid.
internal ref struct InstructionAttributeReader
{
    private const string Declaration = "xmlns";
    private const string DeclarationPrefix = "xmlns:";

    private ReadOnlySpan<char> _rest;

    private InstructionAttributeReader(ReadOnlySpan<char> data)
    {
        _rest = data;
    }

    public static ImmutableArray<KeyValuePair<string, string>> Read(string data)
    {
        var reader = new InstructionAttributeReader(data);
        var attributes = ImmutableArray.CreateBuilder<KeyValuePair<string, string>>();
        var knownNames = new HashSet<string>();
        reader.SkipSpaces();
        while (!reader._rest.IsEmpty)
        {
            if (!reader.ReadName(out var name) || !reader.ReadEqualsSign() || !reader.ReadValue(out var value) || !knownNames.Add(name))
            {
                return [];
            }

            // Only spaces can separate two attributes.
            var hasSpaces = reader.SkipSpaces();
            if (!hasSpaces && !reader._rest.IsEmpty)
            {
                return [];
            }

            // These declare a namespace, and XML does not count them as attributes.
            if (name is not Declaration && !name.StartsWith(DeclarationPrefix, StringComparison.Ordinal))
            {
                attributes.Add(KeyValuePair.Create(name, value));
            }
        }

        return attributes.ToImmutable();
    }

    private bool SkipSpaces()
    {
        var trimmed = _rest.TrimStart(" \t\n\r");
        var hasSpaces = trimmed.Length < _rest.Length;
        _rest = trimmed;
        return hasSpaces;
    }

    private bool ReadName(out string name)
    {
        var length = XmlCharacters.GetNameLength(_rest);
        name = _rest[..length].ToString();
        _rest = _rest[length..];
        return length > 0;
    }

    private bool ReadEqualsSign()
    {
        SkipSpaces();
        if (_rest is not ['=', ..])
        {
            return false;
        }

        _rest = _rest[1..];
        SkipSpaces();
        return true;
    }

    private bool ReadValue(out string value)
    {
        value = "";
        if (_rest is not ['"' or '\'', ..])
        {
            return false;
        }

        var length = _rest[1..].IndexOf(_rest[0]);
        if (length < 0)
        {
            return false;
        }

        var source = _rest.Slice(1, length);
        _rest = _rest[(length + 2)..];
        var text = new StringBuilder(length);
        while (!source.IsEmpty)
        {
            if (source[0] is '&')
            {
                if (!ReadReference(ref source, text))
                {
                    return false;
                }

                continue;
            }

            if (Rune.DecodeFromUtf16(source, out var character, out var characterLength) is not OperationStatus.Done || character.Value is '<' || !XmlCharacters.IsCharacter(character.Value))
            {
                return false;
            }

            var normalized = character.Value is '\t' or '\n' or '\r'
                ? new Rune(' ')
                : character;
            text.Append(normalized);
            source = source[characterLength..];
        }

        value = text.ToString();
        return true;
    }

    private static bool ReadReference(ref ReadOnlySpan<char> source, StringBuilder text)
    {
        var length = source.IndexOf(';');
        if (length < 0)
        {
            return false;
        }

        var reference = source[1..length];
        source = source[(length + 1)..];
        var character = reference switch
        {
            "lt" => '<',
            "gt" => '>',
            "amp" => '&',
            "quot" => '"',
            "apos" => '\'',
            _ => '\0',
        };
        if (character is not '\0')
        {
            text.Append(character);
            return true;
        }

        var isHexadecimal = reference is ['#', 'x', ..];
        if (reference is not ['#', ..])
        {
            return false;
        }

        var digits = isHexadecimal
            ? reference[2..]
            : reference[1..];
        var style = isHexadecimal
            ? NumberStyles.AllowHexSpecifier
            : NumberStyles.None;
        if (!int.TryParse(digits, style, CultureInfo.InvariantCulture, out var codePoint) || !XmlCharacters.IsCharacter(codePoint))
        {
            return false;
        }

        text.Append(new Rune(codePoint));
        return true;
    }
}
