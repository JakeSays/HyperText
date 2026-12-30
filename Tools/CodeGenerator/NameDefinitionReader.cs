using System.Collections.Generic;

namespace HyperText.CodeGenerator;

// Reads a definition file that has one tag or attribute per line.
internal static class NameDefinitionReader
{
    public static List<NameDefinition> Read(string path)
    {
        var definitions = new List<NameDefinition>();
        var previous = "";
        foreach (var line in DefinitionLine.ReadAll(path))
        {
            var name = line.Text;
            if (!IsValid(name))
            {
                throw line.CreateException($"'{name}' has characters other than letters, digits and hyphens");
            }

            // The strict order also rules out duplicates.
            if (string.CompareOrdinal(previous, name) >= 0)
            {
                throw line.CreateException($"'{name}' does not come after '{previous}'");
            }

            var definition = new NameDefinition(name);
            definitions.Add(definition);
            previous = name;
        }

        return definitions;
    }

    private static bool IsValid(string name)
    {
        if (!char.IsAsciiLetter(name[0]))
        {
            return false;
        }

        foreach (var character in name)
        {
            if (!char.IsAsciiLetterOrDigit(character) && character is not '-')
            {
                return false;
            }
        }

        return true;
    }
}
