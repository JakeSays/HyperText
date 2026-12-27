using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Std.Html.TableGenerator;

// Reads the tables of the encodings that have one byte per character. Each table consists of eight lines such as
// "Koi8R 80 2500 2502 ...", with the enum value, the first byte and 16 characters.
internal static class SingleByteIndexReader
{
    private const int FirstByte = 0x80;
    private const int CharactersPerLine = 16;
    private const int CharacterCount = 128;
    private const int LeadingPartCount = 2;

    public static List<SingleByteIndex> Read(string path)
    {
        var indexes = new List<SingleByteIndex>();
        var characters = new StringBuilder();
        var identifier = "";
        foreach (var line in DefinitionLine.ReadAll(path))
        {
            var parts = line.Text.Split(' ');
            if (characters.Length == 0)
            {
                identifier = parts[0];
            }
            else if (parts[0] != identifier)
            {
                throw line.CreateException($"The table of {identifier} is incomplete");
            }

            var expectedStart = (FirstByte + characters.Length).ToString("X2", CultureInfo.InvariantCulture);
            if (parts.Length != LeadingPartCount + CharactersPerLine || parts[1] != expectedStart)
            {
                throw line.CreateException($"A line needs an enum value, {expectedStart} and {CharactersPerLine} characters");
            }

            foreach (var part in parts.AsSpan(LeadingPartCount))
            {
                if (!ushort.TryParse(part, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var character))
                {
                    throw line.CreateException($"'{part}' is not a hexadecimal character");
                }

                characters.Append((char)character);
            }

            if (characters.Length == CharacterCount)
            {
                var index = new SingleByteIndex(identifier, characters.ToString());
                indexes.Add(index);
                characters.Clear();
            }
        }

        if (characters.Length > 0)
        {
            throw new InvalidDataException($"{path}: The table of {identifier} is incomplete");
        }

        return indexes;
    }
}
