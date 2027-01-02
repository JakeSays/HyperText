using System.Collections.Generic;
using System.Text;

namespace HyperText.CodeGenerator;

/// <summary>Collects lines of C#, and indents them by the depth of the open blocks.</summary>
public sealed class SourceBuilder
{
    private const int SpacesPerLevel = 4;
    private const int MaximumLineLength = 120;
    private const int MaximumCommentLineLength = 100;

    private readonly StringBuilder _text = new();
    private int _level;

    /// <summary>Adds a line.</summary>
    /// <param name="line">The line. Its indentation comes from the open blocks.</param>
    public void AppendLine(string line)
    {
        _text.Append(' ', _level * SpacesPerLevel);
        _text.Append(line);
        _text.Append('\n');
    }

    /// <summary>Adds an empty line.</summary>
    public void AppendEmptyLine()
    {
        _text.Append('\n');
    }

    /// <summary>Adds a comment. A long one continues on further lines.</summary>
    /// <param name="comment">The text after the slashes.</param>
    public void AppendComment(string comment)
    {
        AppendWrapped(comment.Split(' '), "//", MaximumCommentLineLength - (_level * SpacesPerLevel));
    }

    /// <summary>
    /// Adds the summary of a documentation comment. A long one continues on further lines.
    /// </summary>
    /// <param name="summary">The text inside the element.</param>
    public void AppendSummary(string summary)
    {
        const string start = "/// <summary>";
        const string end = "</summary>";
        var maximumLength = MaximumCommentLineLength - (_level * SpacesPerLevel);
        if (start.Length + summary.Length + end.Length <= maximumLength)
        {
            AppendLine($"{start}{summary}{end}");
            return;
        }

        AppendLine(start);
        AppendWrapped(summary.Split(' '), "///", maximumLength);
        AppendLine($"/// {end}");
    }

    /// <summary>
    /// Adds string literals with commas between them, on as many lines as needed.
    /// </summary>
    /// <param name="texts">The texts inside the quotation marks.</param>
    /// <param name="end">The text after the last literal, which replaces the comma.</param>
    public void AppendLiteralList(List<string> texts, string end)
    {
        AppendList(texts.ConvertAll(text => $"\"{text}\""), ",", end);
    }

    /// <summary>Adds texts with a separator between them, on as many lines as needed.</summary>
    /// <param name="texts">The texts.</param>
    /// <param name="separator">The text after each text except the last one.</param>
    /// <param name="end">The text after the last one, or null for the separator.</param>
    public void AppendList(List<string> texts, string separator, string? end = null)
    {
        var words = texts.ConvertAll(text => $"{text}{separator}");
        words[^1] = $"{texts[^1]}{end ?? separator}";
        AppendWrapped([.. words], "", MaximumLineLength - (_level * SpacesPerLevel));
    }

    /// <summary>Adds an opening brace, and indents the lines after it.</summary>
    public void OpenBlock()
    {
        AppendLine("{");
        Indent();
    }

    /// <summary>Adds the closing brace of the innermost block.</summary>
    public void CloseBlock()
    {
        Outdent();
        AppendLine("}");
    }

    /// <summary>Moves the next lines to the right by one level.</summary>
    public void Indent()
    {
        _level++;
    }

    /// <summary>Moves the next lines to the left by one level.</summary>
    public void Outdent()
    {
        _level--;
    }

    /// <summary>Returns all lines.</summary>
    /// <returns>The code.</returns>
    public override string ToString()
    {
        return _text.ToString();
    }

    private void AppendWrapped(string[] words, string lineStart, int maximumLength)
    {
        var line = lineStart;
        foreach (var word in words)
        {
            if (line.Length + 1 + word.Length > maximumLength)
            {
                AppendLine(line);
                line = lineStart;
            }

            line = line is ""
                ? word
                : $"{line} {word}";
        }

        AppendLine(line);
    }
}
