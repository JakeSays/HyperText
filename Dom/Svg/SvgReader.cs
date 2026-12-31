using System;
using System.Globalization;

namespace HyperText.Dom.Svg;

// Reads the parts of an attribute value of SVG. If a method finds something else, the position
// stays the same.
internal ref struct SvgReader
{
    private readonly ReadOnlySpan<char> _text;
    private int _position;

    public readonly bool IsAtEnd => _position == _text.Length;

    // At the end of the text, this is a character that never occurs in a value.
    public readonly char Next => IsAtEnd
        ? '\0'
        : _text[_position];

    public SvgReader(ReadOnlySpan<char> text)
    {
        _text = text;
    }

    public void SkipSpaces()
    {
        while (!IsAtEnd && AsciiWhiteSpace.Contains(_text[_position]))
        {
            _position++;
        }
    }

    // White space with a single comma in it, or only one of them. The result is true if there was a
    // comma.
    public bool SkipSeparator()
    {
        SkipSpaces();
        if (!SkipCharacter(','))
        {
            return false;
        }

        SkipSpaces();
        return true;
    }

    public bool SkipCharacter(char character)
    {
        if (Next != character || IsAtEnd)
        {
            return false;
        }

        _position++;
        return true;
    }

    // At least one digit has to follow a decimal point.
    public bool ReadNumber(out double number)
    {
        number = 0;
        var end = _position;
        if (end < _text.Length && _text[end] is '-' or '+')
        {
            end++;
        }

        var integerEnd = SkipDigits(end);
        var hasInteger = integerEnd > end;
        end = integerEnd;
        if (end < _text.Length && _text[end] is '.')
        {
            var fractionEnd = SkipDigits(end + 1);
            if (fractionEnd == end + 1)
            {
                return false;
            }

            end = fractionEnd;
        }
        else if (!hasInteger)
        {
            return false;
        }

        if (!SkipExponent(end, out end))
        {
            return false;
        }

        number = double.Parse(_text[_position..end], NumberStyles.Float, CultureInfo.InvariantCulture);
        if (!double.IsFinite(number))
        {
            return false;
        }

        _position = end;
        return true;
    }

    // One of the digits in the command for an arc. Another number can follow immediately.
    public bool ReadFlag(out double flag)
    {
        flag = Next is '1'
            ? 1
            : 0;
        return SkipCharacter('0') || SkipCharacter('1');
    }

    public ReadOnlySpan<char> ReadLetters()
    {
        var start = _position;
        while (!IsAtEnd && char.IsAsciiLetter(_text[_position]))
        {
            _position++;
        }

        return _text[start.._position];
    }

    // Everything between a parenthesis at the position and the one that belongs to it. There can be
    // other pairs in the text.
    public bool ReadParentheses(out ReadOnlySpan<char> content)
    {
        content = default;
        if (Next is not '(')
        {
            return false;
        }

        var depth = 0;
        for (var i = _position; i < _text.Length; i++)
        {
            if (_text[i] is '(')
            {
                depth++;
            }
            else if (_text[i] is ')')
            {
                depth--;
            }

            if (depth == 0)
            {
                content = _text[(_position + 1)..i];
                _position = i + 1;
                return true;
            }
        }

        return false;
    }

    private readonly int SkipDigits(int start)
    {
        var end = start;
        while (end < _text.Length && char.IsAsciiDigit(_text[end]))
        {
            end++;
        }

        return end;
    }

    // An "e" can also be the start of the units "em" and "ex". Otherwise, at least one digit has to
    // follow.
    private readonly bool SkipExponent(int start, out int end)
    {
        end = start;
        var firstDigit = start + 1;
        if (start == _text.Length || _text[start] is not ('e' or 'E') || (firstDigit < _text.Length && _text[firstDigit] is 'm' or 'M' or 'x' or 'X'))
        {
            return true;
        }

        if (firstDigit < _text.Length && _text[firstDigit] is '-' or '+')
        {
            firstDigit++;
        }

        end = SkipDigits(firstDigit);
        return end > firstDigit;
    }
}
