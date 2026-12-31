using System;
using System.Globalization;
using System.Text;

namespace HyperText.Css.Syntax;

// Turns text into identifiers and strings of CSS, as the CSS Object Model defines it.
internal static class CssTextFormat
{
    private const char ReplacementCharacter = '\uFFFD';

    // An identifier must not start with a digit. The characters after "#" do not have this
    // restriction.
    public static void AppendIdentifier(StringBuilder output, ReadOnlySpan<char> text, bool canStartWithDigit = false)
    {
        for (var i = 0; i < text.Length; i++)
        {
            var character = text[i];
            var isAtStart = !canStartWithDigit && (i == 0 || (i == 1 && text[0] is '-'));
            if (character is '\0')
            {
                output.Append(ReplacementCharacter);
            }
            else if (IsAsciiControl(character) || (isAtStart && char.IsAsciiDigit(character)))
            {
                AppendCodePoint(output, character);
            }
            else if (CssCharacters.IsName(character) && (text is not "-" || canStartWithDigit))
            {
                output.Append(character);
            }
            else
            {
                output.Append('\\').Append(character);
            }
        }
    }

    public static void AppendString(StringBuilder output, ReadOnlySpan<char> text)
    {
        output.Append('"');
        foreach (var character in text)
        {
            if (character is '\0')
            {
                output.Append(ReplacementCharacter);
            }
            else if (IsAsciiControl(character))
            {
                AppendCodePoint(output, character);
            }
            else if (character is '"' or '\\')
            {
                output.Append('\\').Append(character);
            }
            else
            {
                output.Append(character);
            }
        }

        output.Append('"');
    }

    private static bool IsAsciiControl(char character)
    {
        return character is <= '\u001F' or '\u007F';
    }

    // The space ends the number, and is not a part of the text.
    private static void AppendCodePoint(StringBuilder output, char character)
    {
        output.Append(CultureInfo.InvariantCulture, $"\\{(int)character:x} ");
    }
}
