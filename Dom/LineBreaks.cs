using System;
using System.Text;

namespace HyperText.Dom;

// The three ways to end a line: LF, CR and CR LF. In contrast to string.ReplaceLineEndings, no
// other characters count.
internal static class LineBreaks
{
    public static string Normalize(string text, string lineBreak)
    {
        if (!text.AsSpan().ContainsAny('\r', '\n'))
        {
            return text;
        }

        var output = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            switch (text[i])
            {
                case '\r':
                    output.Append(lineBreak);
                    if (i + 1 < text.Length && text[i + 1] is '\n')
                    {
                        i++;
                    }

                    break;
                case '\n':
                    output.Append(lineBreak);
                    break;
                default:
                    output.Append(text[i]);
                    break;
            }
        }

        return output.ToString();
    }
}
