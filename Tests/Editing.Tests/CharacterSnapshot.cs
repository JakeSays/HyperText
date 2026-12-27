using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;
using Std.Html.Dom;
using Std.Html.Editing.Commands;
using Std.Html.Editing.Content;
using Std.Html.Editing.Formats;
using Text = Std.Html.Dom.Text;

namespace Std.Html.Editing.Tests;

// All visible characters of a message with their formats, for a comparison with the state after a command.
internal sealed class CharacterSnapshot
{
    private readonly List<char> _characters = [];
    private readonly List<string?[]> _formats = [];
    private readonly List<bool> _isSelected = [];

    // The number of characters before the selection
    private readonly int _startIndex;

    public string AllText { get; }

    // Whether any text is selected.
    public bool HasSelectedText { get; }

    public CharacterSnapshot(EditSession session)
    {
        var start = session.Start;
        var end = session.End;
        for (var paragraph = session.Paragraphs.FindFirst(); paragraph is not null; paragraph = session.Paragraphs.FindNext(paragraph))
        {
            foreach (var leaf in paragraph.Leaves)
            {
                if (leaf is not Text text)
                {
                    var isBeforeStart = DomPosition.GetBefore(leaf).CompareTo(start) < 0;
                    _startIndex += isBeforeStart
                        ? 1
                        : 0;
                    Add(Paragraph.Symbol, [], !isBeforeStart && DomPosition.GetAfter(leaf).CompareTo(end) <= 0);
                    continue;
                }

                var formats = FindFormats(session.Tree, text);
                for (var i = 0; i < text.Length; i++)
                {
                    // Commands exchange, add and remove spaces.
                    if (!char.IsWhiteSpace(text.Data[i]))
                    {
                        var isBeforeStart = new DomPosition(text, i).CompareTo(start) < 0;
                        _startIndex += isBeforeStart
                            ? 1
                            : 0;
                        Add(text.Data[i], formats, !isBeforeStart && new DomPosition(text, i + 1).CompareTo(end) <= 0);
                    }
                }
            }
        }

        for (var i = 0; i < _characters.Count; i++)
        {
            HasSelectedText |= _isSelected[i] && _characters[i] != Paragraph.Symbol;
        }

        AllText = new string(_characters.ToArray());
    }

    // The text with another one in place of the selection
    public string Replace(string replacement)
    {
        var result = new StringBuilder();
        for (var i = 0; i < _characters.Count; i++)
        {
            if (i == _startIndex)
            {
                result.Append(replacement);
            }

            if (!_isSelected[i])
            {
                result.Append(_characters[i]);
            }
        }

        if (_startIndex == _characters.Count)
        {
            result.Append(replacement);
        }

        return result.ToString();
    }

    // Finds a difference to an earlier state, apart from the formats that the command changes. For selected characters, one format
    // can have another value, and the others cannot.
    public string? FindDifference(CharacterSnapshot before, CharacterFormat? changedFormat, ImmutableArray<CharacterFormat> ignoredFormats)
    {
        if (_characters.Count != before._characters.Count)
        {
            return $"There are {_characters.Count} characters and not {before._characters.Count}.";
        }

        for (var i = 0; i < _characters.Count; i++)
        {
            if (_characters[i] != before._characters[i])
            {
                return $"Character {i} is {_characters[i]} and not {before._characters[i]}.";
            }

            for (var format = 0; format < _formats[i].Length; format++)
            {
                var current = CharacterFormats.All[format];
                var canDiffer = ignoredFormats.Contains(current) || (current == changedFormat && before._isSelected[i]);
                if (!canDiffer && _formats[i][format] != before._formats[i][format])
                {
                    return $"Format {format} of character {i} ({_characters[i]}) is {_formats[i][format]} and not {before._formats[i][format]}.";
                }
            }
        }

        return null;
    }

    private void Add(char character, string?[] formats, bool isSelected)
    {
        _characters.Add(character);
        _formats.Add(formats);
        _isSelected.Add(isSelected);
    }

    private static string?[] FindFormats(ContentTree tree, Text text)
    {
        var values = new string?[CharacterFormats.All.Length];
        for (var i = 0; i < values.Length; i++)
        {
            values[i] = CharacterFormats.All[i].FindValue(tree, text);
        }

        return values;
    }
}
