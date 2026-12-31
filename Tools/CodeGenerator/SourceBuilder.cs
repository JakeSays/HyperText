using System.Collections.Generic;
using System.Text;

namespace HyperText.CodeGenerator;

// Collects lines of C# and indents them by the depth of the open blocks.
internal sealed class SourceBuilder
{
    private const int SpacesPerLevel = 4;
    private const int MaximumLineLength = 120;
    private const int MaximumCommentLineLength = 100;

    private readonly StringBuilder _text = new();
    private int _level;

    public void AppendLine(string line)
    {
        _text.Append(' ', _level * SpacesPerLevel);
        _text.Append(line);
        _text.Append('\n');
    }

    public void AppendEmptyLine()
    {
        _text.Append('\n');
    }

    // A long comment continues on further lines.
    public void AppendComment(string comment)
    {
        AppendWrapped(comment.Split(' '), "//", MaximumCommentLineLength - (_level * SpacesPerLevel));
    }

    // A long summary continues on further lines.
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

    // The last string literal has the given text after it instead of a comma.
    public void AppendLiteralList(List<string> texts, string end)
    {
        AppendList(texts.ConvertAll(text => $"\"{text}\""), ",", end);
    }

    // The separator follows after each text except the last one, which has the end after it.
    public void AppendList(List<string> texts, string separator, string? end = null)
    {
        var words = texts.ConvertAll(text => $"{text}{separator}");
        words[^1] = $"{texts[^1]}{end ?? separator}";
        AppendWrapped([.. words], "", MaximumLineLength - (_level * SpacesPerLevel));
    }

    public void OpenBlock()
    {
        AppendLine("{");
        Indent();
    }

    public void CloseBlock()
    {
        Outdent();
        AppendLine("}");
    }

    public void Indent()
    {
        _level++;
    }

    public void Outdent()
    {
        _level--;
    }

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
