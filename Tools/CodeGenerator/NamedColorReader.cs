using System.Collections.Generic;
using System.Linq;

namespace HyperText.CodeGenerator;

// Reads the definition file of the color keywords. A line looks like "aliceblue F0F8FF".
internal static class NamedColorReader
{
    private const int DigitCount = 6;

    public static List<NamedColor> Read(string path)
    {
        var colors = new List<NamedColor>();
        var previousName = "";
        foreach (var line in DefinitionLine.ReadAll(path))
        {
            if (line.Text.Split(' ') is not [var name, var digits] || !name.All(char.IsAsciiLetterLower))
            {
                throw line.CreateException("A line needs a name in lower case and a color");
            }

            if (digits.Length != DigitCount || !digits.All(char.IsAsciiHexDigitUpper))
            {
                throw line.CreateException($"'{digits}' is not a color of {DigitCount} hexadecimal digits");
            }

            if (string.CompareOrdinal(name, previousName) <= 0)
            {
                throw line.CreateException($"'{name}' does not come after '{previousName}'");
            }

            var color = new NamedColor(name, digits);
            colors.Add(color);
            previousName = name;
        }

        return colors;
    }
}
