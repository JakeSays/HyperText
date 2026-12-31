using System;
using HyperText.Dom;

namespace HyperText.Parsing;

// Finds the places of the attributes in the source of a complete tag. The tokenizer does not record
// them, because only the source view needs them. The rules are those of the tokenizer states for
// tags.
internal ref struct TagSourceScanner
{
    private const string EmptyEndTag = "</>";

    private readonly ReadOnlySpan<char> _source;

    private int _position;

    // The places of the current attribute. If the value is missing, its place is empty and directly
    // after the name.
    public Range Name { get; private set; }

    public Range Value { get; private set; }

    public TagSourceScanner(ReadOnlySpan<char> source)
    {
        _source = source;
        SkipIgnoredMarkup();
        var isEndTag = source[_position..] is ['<', '/', ..];
        _position += isEndTag
            ? 2
            : 1;
        while (!IsAtEnd() && !AsciiWhiteSpace.Contains(_source[_position]) && _source[_position] is not '/')
        {
            _position++;
        }
    }

    // The result is false after the last attribute.
    public bool MoveNext()
    {
        SkipWhiteSpace();
        while (!IsAtEnd() && _source[_position] is '/')
        {
            _position++;
            SkipWhiteSpace();
        }

        if (IsAtEnd())
        {
            return false;
        }

        ReadName();
        SkipWhiteSpace();
        if (!IsAtEnd() && _source[_position] is '=')
        {
            _position++;
            SkipWhiteSpace();
            ReadValue();
        }

        return true;
    }

    // NULs and empty end tags do not become tokens, so they are part of the source of the next one.
    private void SkipIgnoredMarkup()
    {
        while (true)
        {
            if (_source[_position] is '\0')
            {
                _position++;
            }
            else if (_source[_position..].StartsWith(EmptyEndTag))
            {
                _position += EmptyEndTag.Length;
            }
            else
            {
                return;
            }
        }
    }

    private void ReadName()
    {
        // The first character belongs to the name even if it is an equals sign.
        var start = _position;
        _position++;
        while (!IsAtEnd() && !AsciiWhiteSpace.Contains(_source[_position]) && _source[_position] is not ('/' or '='))
        {
            _position++;
        }

        Name = start.._position;
        Value = _position.._position;
    }

    private void ReadValue()
    {
        if (IsAtEnd())
        {
            return;
        }

        var quote = _source[_position];
        if (quote is '"' or '\'')
        {
            var start = _position + 1;
            var end = start + _source[start..].IndexOf(quote);
            Value = start..end;
            _position = end + 1;
            return;
        }

        var unquotedStart = _position;
        while (!IsAtEnd() && !AsciiWhiteSpace.Contains(_source[_position]))
        {
            _position++;
        }

        Value = unquotedStart.._position;
    }

    private void SkipWhiteSpace()
    {
        while (_position < _source.Length && AsciiWhiteSpace.Contains(_source[_position]))
        {
            _position++;
        }
    }

    // A ">" outside of a quoted value is always the end of the tag.
    private bool IsAtEnd()
    {
        return _position >= _source.Length || _source[_position] is '>';
    }
}
