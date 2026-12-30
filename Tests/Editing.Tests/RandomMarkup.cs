using System;
using System.Text;

namespace HyperText.Editing.Tests;

// Creates small messages with everything that commands have to handle.
internal sealed class RandomMarkup
{
    private const int MaximumDepth = 4;

    private static readonly string[] Words = ["a", "bc", "d e", " f", "g ", "&nbsp;h", "👍", "x\n  y", "שלום", " "];

    private static readonly string[] InlineElements =
    [
        "b",
        "i",
        "u",
        "s",
        "sup",
        "strong class=k",
        "span style=\"color: red\"",
        "span style=\"font-size: 20px; font-weight: bold\"",
        "span style=\"text-decoration: underline\"",
        "font color=blue face=Arial",
        "a href=x",
        "span",
    ];

    private static readonly string[] BlockElements =
    [
        "div",
        "div",
        "p",
        "h2",
        "pre",
        "blockquote type=cite",
        "blockquote style=\"margin: 0 0 0 40px; border: none\"",
        "center",
        "div style=\"text-decoration: underline\"",
        "div style=\"white-space: pre-wrap\"",
        "div class=htmlcontrol-signature",
    ];

    private readonly Random _random;
    private readonly StringBuilder _markup = new();

    public RandomMarkup(Random random)
    {
        _random = random;
    }

    public string Create()
    {
        AddBlocks(0);
        return _markup.ToString();
    }

    private void AddBlocks(int depth)
    {
        const int MaximumCount = 4;
        var count = _random.Next(MaximumCount + 1);
        for (var i = 0; i < count; i++)
        {
            AddBlock(depth);
            if (IsChosen(4))
            {
                _markup.Append('\n');
            }
        }
    }

    private void AddBlock(int depth)
    {
        if (IsChosen(5) || depth >= MaximumDepth)
        {
            AddInlines(0);
        }
        else if (IsChosen(6))
        {
            AddList(depth);
        }
        else if (IsChosen(8))
        {
            AddTable(depth);
        }
        else if (IsChosen(12))
        {
            _markup.Append("<hr>");
        }
        else
        {
            var element = BlockElements[_random.Next(BlockElements.Length)];
            _markup.Append('<').Append(element).Append('>');
            if (IsChosen(4) && !element.StartsWith('p') && !element.StartsWith('h'))
            {
                AddBlocks(depth + 1);
            }
            else
            {
                AddInlines(0);
            }

            _markup.Append("</").Append(element.Split(' ')[0]).Append('>');
        }
    }

    private void AddList(int depth)
    {
        const int MaximumCount = 3;
        var element = IsChosen(2)
            ? "ul"
            : "ol";
        _markup.Append('<').Append(element).Append('>');
        var count = 1 + _random.Next(MaximumCount);
        for (var i = 0; i < count; i++)
        {
            _markup.Append("<li>");
            if (IsChosen(5))
            {
                AddBlocks(depth + 1);
            }
            else
            {
                AddInlines(0);
            }

            if (IsChosen(4) && depth < MaximumDepth)
            {
                AddList(depth + 1);
            }

            _markup.Append("</li>");
        }

        _markup.Append("</").Append(element).Append('>');
    }

    private void AddTable(int depth)
    {
        const int RowCount = 2;
        const int ColumnCount = 2;
        _markup.Append("<table>");
        for (var row = 0; row < RowCount; row++)
        {
            _markup.Append("<tr>");
            for (var column = 0; column < ColumnCount; column++)
            {
                var startTag = IsChosen(6)
                    ? "<td colspan=2>"
                    : "<td>";
                _markup.Append(startTag);
                if (IsChosen(3))
                {
                    AddBlocks(depth + 1);
                }
                else
                {
                    AddInlines(0);
                }

                _markup.Append("</td>");
            }

            _markup.Append("</tr>");
        }

        _markup.Append("</table>");
    }

    private void AddInlines(int depth)
    {
        const int MaximumCount = 4;
        var count = _random.Next(MaximumCount + 1);
        for (var i = 0; i < count; i++)
        {
            if (IsChosen(6))
            {
                _markup.Append("<br>");
            }
            else if (IsChosen(12))
            {
                _markup.Append("<img width=\"5\" height=\"5\">");
            }
            else if (IsChosen(3) && depth < MaximumDepth)
            {
                var element = InlineElements[_random.Next(InlineElements.Length)];
                _markup.Append('<').Append(element).Append('>');
                AddInlines(depth + 1);
                _markup.Append("</").Append(element.Split(' ')[0]).Append('>');
            }
            else
            {
                _markup.Append(Words[_random.Next(Words.Length)]);
            }
        }
    }

    // True in one of several cases
    private bool IsChosen(int count)
    {
        return _random.Next(count) == 0;
    }
}
