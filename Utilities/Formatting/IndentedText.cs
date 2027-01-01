using System;
using System.Text;

namespace HyperText.Utilities.Formatting;

// Collects a text whose lines are indented according to their depth.
internal sealed class IndentedText
{
    private const char LineBreak = '\n';
    private const string WhiteSpace = " \t\r\n\f";

    private readonly SourceFormatOptions _options;
    private readonly StringBuilder _output = new();
    private bool _isLineStart = true;

    // Whether a space separates the next text from the previous one, unless a new line starts.
    private bool _hasSpace;

    public int Depth { get; set; }

    public IndentedText(SourceFormatOptions options)
    {
        _options = options;
    }

    public override string ToString()
    {
        return _output.ToString();
    }

    // Nothing happens if the current line is empty.
    public void StartLine()
    {
        if (!_isLineStart)
        {
            _output.Append(LineBreak);
            _isLineStart = true;
        }

        _hasSpace = false;
    }

    public void AddSpace()
    {
        _hasSpace = true;
    }

    public void Add(ReadOnlySpan<char> text)
    {
        if (text.IsEmpty)
        {
            return;
        }

        if (_isLineStart)
        {
            _output.Append(' ', _options.IndentationSize * int.Min(Depth, _options.MaximumDepth));
        }
        else if (_hasSpace)
        {
            _output.Append(' ');
        }

        _hasSpace = false;
        _isLineStart = false;
        _output.Append(text);
    }

    // All white space becomes a single space, as in the layout of a page.
    public void AddWords(ReadOnlySpan<char> text)
    {
        var rest = text;
        while (!rest.IsEmpty)
        {
            var length = rest.IndexOfAny(WhiteSpace);
            if (length < 0)
            {
                Add(rest);
                return;
            }

            Add(rest[..length]);
            AddSpace();
            rest = rest[length..].TrimStart(WhiteSpace);
        }
    }

    // Everything stays as it is, for example in preformatted text.
    public void AddUnchanged(ReadOnlySpan<char> text)
    {
        if (!text.IsEmpty)
        {
            _output.Append(text);
            _isLineStart = false;
            _hasSpace = false;
        }
    }

    // Adds whole lines, which keep their indentation in relation to each other.
    public void AddLines(string text)
    {
        var lines = text.ReplaceLineEndings("\n").Trim(LineBreak).Split(LineBreak);
        var indentation = FindIndentation(lines);
        StartLine();
        foreach (var line in lines)
        {
            var content = line.AsSpan().TrimEnd(WhiteSpace);
            if (content.IsEmpty)
            {
                _output.Append(LineBreak);
                continue;
            }

            Add(content[int.Min(indentation, CountSpaces(content))..]);
            StartLine();
        }
    }

    // The white space that all lines have in common. The first one often starts in the middle of a
    // line, so its own does not count.
    private static int FindIndentation(string[] lines)
    {
        var indentation = int.MaxValue;
        foreach (var line in lines.AsSpan(1))
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                indentation = int.Min(indentation, CountSpaces(line));
            }
        }

        return indentation;
    }

    private static int CountSpaces(ReadOnlySpan<char> line)
    {
        return line.Length - line.TrimStart(WhiteSpace).Length;
    }
}
