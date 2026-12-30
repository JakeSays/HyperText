using System;
using System.Buffers;
using System.Text;

namespace HyperText.Dom;

// Replaces the characters that have a meaning in markup.
internal static class MarkupEscaper
{
    private static readonly SearchValues<char> HtmlTextCharacters = SearchValues.Create("&\u00A0<>");
    private static readonly SearchValues<char> HtmlAttributeCharacters = SearchValues.Create("&\u00A0<>\"");
    private static readonly SearchValues<char> XmlTextCharacters = SearchValues.Create("&<>");
    private static readonly SearchValues<char> XmlAttributeCharacters = SearchValues.Create("&<>\"\t\n\r");

    public static void AppendHtmlText(StringBuilder output, ReadOnlySpan<char> text)
    {
        Append(output, text, HtmlTextCharacters);
    }

    public static void AppendHtmlAttribute(StringBuilder output, ReadOnlySpan<char> text)
    {
        Append(output, text, HtmlAttributeCharacters);
    }

    public static void AppendXmlText(StringBuilder output, ReadOnlySpan<char> text)
    {
        Append(output, text, XmlTextCharacters);
    }

    public static void AppendXmlAttribute(StringBuilder output, ReadOnlySpan<char> text)
    {
        Append(output, text, XmlAttributeCharacters);
    }

    private static void Append(StringBuilder output, ReadOnlySpan<char> text, SearchValues<char> escapedCharacters)
    {
        while (true)
        {
            var length = text.IndexOfAny(escapedCharacters);
            if (length < 0)
            {
                output.Append(text);
                return;
            }

            output.Append(text[..length]);
            var replacement = text[length] switch
            {
                '&' => "&amp;",
                '<' => "&lt;",
                '>' => "&gt;",
                '"' => "&quot;",
                '\u00A0' => "&nbsp;",
                '\t' => "&#9;",
                '\n' => "&#10;",
                '\r' => "&#13;",
                _ => throw new ArgumentException("The character lacks a replacement.", nameof(escapedCharacters)),
            };
            output.Append(replacement);
            text = text[(length + 1)..];
        }
    }
}
