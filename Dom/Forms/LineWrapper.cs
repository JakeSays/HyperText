using System;
using System.Text;

namespace HyperText.Dom.Forms;

// Breaks a text into lines of a limited length, at spaces where possible.
internal static class LineWrapper
{
    public static string Wrap(string text, int maximumLength)
    {
        var output = new StringBuilder(text.Length);
        foreach (var range in text.AsSpan().Split('\n'))
        {
            if (range.Start.Value > 0)
            {
                output.Append('\n');
            }

            AppendLine(output, text.AsSpan(range), maximumLength);
        }

        return output.ToString();
    }

    private static void AppendLine(StringBuilder output, ReadOnlySpan<char> line, int maximumLength)
    {
        while (line.Length > maximumLength)
        {
            // The space stays at the end of its line, so that the text is complete.
            var length = line[..maximumLength].LastIndexOf(' ') + 1;
            if (length == 0)
            {
                length = maximumLength > 1 && char.IsHighSurrogate(line[maximumLength - 1])
                    ? maximumLength - 1
                    : maximumLength;
            }

            output.Append(line[..length]).Append('\n');
            line = line[length..];
        }

        output.Append(line);
    }
}
