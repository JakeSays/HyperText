using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace HyperText.CodeGenerator;

// Reads the definition file of the encodings. A line looks like "Gbk GBK chinese gb2312 gbk".
internal static class EncodingDefinitionReader
{
    // The enum value, the name and at least one label.
    private const int MinimumPartCount = 3;

    public static List<EncodingDefinition> Read(string path)
    {
        var definitions = new List<EncodingDefinition>();
        var labels = new HashSet<string>();
        foreach (var line in DefinitionLine.ReadAll(path))
        {
            var parts = line.Text.Split(' ');
            if (parts.Length < MinimumPartCount || !parts[0].All(char.IsAsciiLetterOrDigit))
            {
                throw line.CreateException("A line needs an enum value, a name and labels");
            }

            foreach (var label in parts.AsSpan(2))
            {
                if (label is "" || label.Any(char.IsAsciiLetterUpper))
                {
                    throw line.CreateException($"'{label}' is not a label in lower case");
                }

                if (!labels.Add(label))
                {
                    throw line.CreateException($"'{label}' occurs twice");
                }
            }

            var definition = new EncodingDefinition(parts[0], parts[1], ImmutableArray.Create(parts, 2, parts.Length - 2));
            definitions.Add(definition);
        }

        return definitions;
    }
}
