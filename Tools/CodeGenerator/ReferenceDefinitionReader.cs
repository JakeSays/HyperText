using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HyperText.CodeGenerator;

// Reads the definition file of the character references. A line looks like "nvlt; U+003C U+20D2".
internal static class ReferenceDefinitionReader
{
    private const string CodePointPrefix = "U+";

    public static List<ReferenceDefinition> Read(string path)
    {
        var definitions = new List<ReferenceDefinition>();
        var previous = "";
        foreach (var line in DefinitionLine.ReadAll(path))
        {
            var definition = Parse(line);

            // The strict order also rules out duplicates.
            if (string.CompareOrdinal(previous, definition.Name) >= 0)
            {
                throw line.CreateException($"'{definition.Name}' does not come after '{previous}'");
            }

            definitions.Add(definition);
            previous = definition.Name;
        }

        return definitions;
    }

    private static ReferenceDefinition Parse(DefinitionLine line)
    {
        var parts = line.Text.Split(' ');
        var name = parts[0];
        if (!IsValid(name))
        {
            throw line.CreateException($"'{name}' is not made of letters and digits with an optional semicolon at the end");
        }

        var text = new StringBuilder();
        foreach (var part in parts.AsSpan(1))
        {
            if (!ReadCodePoint(part, out var codePoint))
            {
                throw line.CreateException($"'{part}' is not a code point such as U+00E9");
            }

            text.Append(codePoint);
        }

        // The parser's result has room for two UTF-16 units.
        if (text.Length is not (1 or 2))
        {
            throw line.CreateException($"'{name}' needs a text of one or two UTF-16 units");
        }

        return new ReferenceDefinition(name, text.ToString());
    }

    private static bool IsValid(string name)
    {
        var letters = name.EndsWith(';')
            ? name.AsSpan(0, name.Length - 1)
            : name;
        foreach (var character in letters)
        {
            if (!char.IsAsciiLetterOrDigit(character))
            {
                return false;
            }
        }

        return letters is not [];
    }

    private static bool ReadCodePoint(string text, out Rune codePoint)
    {
        codePoint = default;
        return text.StartsWith(CodePointPrefix, StringComparison.Ordinal)
            && int.TryParse(text.AsSpan(CodePointPrefix.Length), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value)
            && Rune.TryCreate(value, out codePoint);
    }
}
