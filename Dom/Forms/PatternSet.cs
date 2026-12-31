using System.Buffers;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace HyperText.Dom.Forms;

// What the square brackets of a JavaScript pattern contain: characters and, in a few cases, whole
// words.
internal sealed class PatternSet
{
    private readonly HashSet<string> _words = [];
    private CodePointSet _characters;

    public bool HasWords => _words.Count > 0;

    public PatternSet()
        : this(new CodePointSet())
    {
    }

    public PatternSet(CodePointSet characters)
    {
        _characters = characters;
    }

    // A word of one character is the same as this character.
    public void AddWord(string word)
    {
        if (Rune.DecodeFromUtf16(word, out var character, out var length) is OperationStatus.Done && length == word.Length)
        {
            _characters = _characters.Unite(CodePointSet.Create(character.Value, character.Value));
        }
        else
        {
            _words.Add(word);
        }
    }

    public void Unite(PatternSet other)
    {
        _characters = _characters.Unite(other._characters);
        _words.UnionWith(other._words);
    }

    public void Intersect(PatternSet other)
    {
        _characters = _characters.Intersect(other._characters);
        _words.IntersectWith(other._words);
    }

    public void Subtract(PatternSet other)
    {
        _characters = _characters.Subtract(other._characters);
        _words.ExceptWith(other._words);
    }

    public void Invert()
    {
        _characters = _characters.Invert();
    }

    // The longest word has to match first.
    public void AppendPattern(StringBuilder output)
    {
        if (!HasWords)
        {
            _characters.AppendPattern(output);
            return;
        }

        List<string> words = [.. _words];
        words.Sort((first, second) => first.Length == second.Length
            ? string.CompareOrdinal(first, second)
            : second.Length - first.Length);
        output.Append("(?:");
        foreach (var word in words)
        {
            if (word is not "")
            {
                output.Append(Regex.Escape(word)).Append('|');
            }
        }

        _characters.AppendPattern(output);
        if (_words.Contains(""))
        {
            output.Append('|');
        }

        output.Append(')');
    }
}
