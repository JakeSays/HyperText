using System;
using System.Buffers;

namespace HyperText.Dom;

// What the DOM Standard allows in a name. Most rules only exclude what the HTML parser could not
// read back.
internal static class NameRules
{
    private static readonly SearchValues<char> InvalidAttributeCharacters = SearchValues.Create("\0\t\n\f\r /=>");
    private static readonly SearchValues<char> InvalidElementCharacters = SearchValues.Create("\0\t\n\f\r />");
    private static readonly SearchValues<char> InvalidDoctypeCharacters = SearchValues.Create("\0\t\n\f\r >");

    public static bool IsAttributeLocalName(ReadOnlySpan<char> name)
    {
        return !name.IsEmpty && !name.ContainsAny(InvalidAttributeCharacters);
    }

    public static bool IsNamespacePrefix(ReadOnlySpan<char> prefix)
    {
        return !prefix.IsEmpty && !prefix.ContainsAny(InvalidElementCharacters);
    }

    public static bool IsDoctypeName(ReadOnlySpan<char> name)
    {
        return !name.ContainsAny(InvalidDoctypeCharacters);
    }

    public static bool IsElementLocalName(ReadOnlySpan<char> name)
    {
        if (name.IsEmpty)
        {
            return false;
        }

        // The HTML parser creates any name that starts with a letter.
        if (char.IsAsciiLetter(name[0]))
        {
            return !name.ContainsAny(InvalidElementCharacters);
        }

        if (name[0] is not (':' or '_' or >= '\u0080'))
        {
            return false;
        }

        foreach (var character in name[1..])
        {
            if (!char.IsAsciiLetterOrDigit(character) && character is not ('-' or '.' or ':' or '_' or >= '\u0080'))
            {
                return false;
            }
        }

        return true;
    }
}
