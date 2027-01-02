using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HyperText.Dom.Forms;

// Translates a regular expression of JavaScript, with the flag "v" that HTML uses, into one of
// .NET. The two languages look alike, but many details differ. Each method returns false if the
// pattern is not valid.
internal sealed class PatternTranslator
{
    private const int LastCodePoint = 0x10FFFF;
    private const int LastControlCharacter = 0x1F;
    private const string SyntaxCharacters = "^$\\.*+?()[]{}|/";
    private const string ReservedPunctuation = "&-!#%,:;<=>@`~";
    private const string DoublePunctuation = "&!#$%*+,.:;<=>?@^`~";
    private const string SetSyntaxCharacters = "()[]{}/-\\|";
    private const string WordStart = "(?<![A-Za-z0-9_])(?=[A-Za-z0-9_])";
    private const string WordEnd = "(?<=[A-Za-z0-9_])(?![A-Za-z0-9_])";
    private const string WordInside = "(?<=[A-Za-z0-9_])(?=[A-Za-z0-9_])";
    private const string WordOutside = "(?<![A-Za-z0-9_])(?![A-Za-z0-9_])";

    private readonly string _pattern;

    // A pattern with thousands of parentheses must not fill the stack.
    private readonly int _maximumDepth;
    private readonly StringBuilder _output = new();

    // The number of all groups, and the numbers of those with a name.
    private readonly int _groupCount;
    private readonly Dictionary<string, List<int>> _groupNames = [];

    private int _position;
    private int _depth;
    private int _openedGroupCount;
    private bool _isMultiline;
    private bool _matchesLineBreaks;

    private bool IsAtEnd => _position == _pattern.Length;

    private char Next => IsAtEnd
        ? '\0'
        : _pattern[_position];

    private PatternTranslator(string pattern, int maximumDepth)
    {
        _pattern = pattern;
        _maximumDepth = maximumDepth;
        _groupCount = FindGroups();
    }

    // The result matches a whole text. It is null if the pattern is not valid, or if .NET lacks a
    // property that it uses.
    public static string? Translate(string pattern, int maximumDepth)
    {
        var translator = new PatternTranslator(pattern, maximumDepth);
        translator._output.Append("\\A(?:");
        if (!translator.ReadAlternatives() || !translator.IsAtEnd)
        {
            return null;
        }

        return translator._output.Append(")\\z").ToString();
    }

    // References can come before their group, so all groups have to be known at the beginning.
    private int FindGroups()
    {
        var count = 0;
        var setDepth = 0;
        for (var i = 0; i < _pattern.Length; i++)
        {
            switch (_pattern[i])
            {
                case '\\':
                    i++;
                    break;
                case '[':
                    setDepth++;
                    break;
                case ']' when setDepth > 0:
                    setDepth--;
                    break;
                case '(' when setDepth == 0:
                    var rest = _pattern.AsSpan(i + 1);
                    if (!rest.StartsWith('?'))
                    {
                        count++;
                    }
                    else if (rest.StartsWith("?<") && !rest.StartsWith("?<=") && !rest.StartsWith("?<!"))
                    {
                        count++;
                        AddGroupName(rest[2..], count);
                    }

                    break;
            }
        }

        return count;
    }

    private void AddGroupName(ReadOnlySpan<char> text, int number)
    {
        var end = text.IndexOf('>');
        if (end > 0)
        {
            var name = text[..end].ToString();
            if (!_groupNames.TryGetValue(name, out var numbers))
            {
                numbers = [];
                _groupNames.Add(name, numbers);
            }

            numbers.Add(number);
        }
    }

    private bool Read(char character)
    {
        if (IsAtEnd || _pattern[_position] != character)
        {
            return false;
        }

        _position++;
        return true;
    }

    private bool Read(string text)
    {
        if (!_pattern.AsSpan(_position).StartsWith(text))
        {
            return false;
        }

        _position += text.Length;
        return true;
    }

    // The text up to a character, which is skipped.
    private bool ReadUntil(char end, out string text)
    {
        var length = _pattern.AsSpan(_position).IndexOf(end);
        text = length < 0
            ? ""
            : _pattern.Substring(_position, length);
        _position += length + 1;
        return length > 0;
    }

    private bool ReadAlternatives()
    {
        if (_depth >= _maximumDepth)
        {
            return false;
        }

        _depth++;
        while (!IsAtEnd && Next is not ')')
        {
            if (Read('|'))
            {
                _output.Append('|');
            }
            else if (!ReadTerm())
            {
                return false;
            }
        }

        _depth--;
        return true;
    }

    private bool ReadTerm()
    {
        if (ReadAssertion(out var isValid))
        {
            return isValid;
        }

        // The quantifier has to follow the whole term.
        _output.Append("(?:");
        if (!ReadAtom())
        {
            return false;
        }

        _output.Append(')');
        return ReadQuantifier();
    }

    // The result is false if the next term is something else.
    private bool ReadAssertion(out bool isValid)
    {
        isValid = true;
        if (Read('^'))
        {
            var lineStart = _isMultiline
                ? "(?<=\\A|[\\n\\r\\u2028\\u2029])"
                : "\\A";
            _output.Append(lineStart);
            return true;
        }

        if (Read('$'))
        {
            var lineEnd = _isMultiline
                ? "(?=\\z|[\\n\\r\\u2028\\u2029])"
                : "\\z";
            _output.Append(lineEnd);
            return true;
        }

        if (Read("\\b"))
        {
            _output.Append($"(?:{WordStart}|{WordEnd})");
            return true;
        }

        if (Read("\\B"))
        {
            _output.Append($"(?:{WordInside}|{WordOutside})");
            return true;
        }

        ReadOnlySpan<string> starts = ["(?=", "(?!", "(?<=", "(?<!"];
        foreach (var start in starts)
        {
            if (Read(start))
            {
                _output.Append(start);
                isValid = ReadAlternatives() && Read(')');
                _output.Append(')');
                return true;
            }
        }

        return false;
    }

    private bool ReadAtom()
    {
        var next = Next;
        switch (next)
        {
            case '(':
                _position++;
                return ReadGroup();
            case '[':
                return ReadSet(out var set) && Append(set);
            case '.':
                _position++;
                var characters = _matchesLineBreaks
                    ? CodePointSet.Everything
                    : CodePointSet.LineBreaks.Invert();
                characters.AppendPattern(_output);
                return true;
            case '\\':
                _position++;
                return ReadEscape();
            case '*' or '+' or '?' or '{' or '}' or ']' or ')':
                return false;
            default:
                return ReadCodePoint(out var character) && Append(character);
        }
    }

    private bool Append(int character)
    {
        return Append(new PatternSet(CodePointSet.Create(character, character)));
    }

    private bool Append(PatternSet set)
    {
        set.AppendPattern(_output);
        return true;
    }

    private bool ReadCodePoint(out int character)
    {
        if (IsAtEnd)
        {
            character = 0;
            return false;
        }

        character = char.IsSurrogatePair(_pattern, _position)
            ? char.ConvertToUtf32(_pattern, _position)
            : _pattern[_position];
        _position += character > char.MaxValue
            ? 2
            : 1;
        return true;
    }

    private bool ReadGroup()
    {
        var isMultiline = _isMultiline;
        var matchesLineBreaks = _matchesLineBreaks;
        if (!ReadGroupStart() || !ReadAlternatives() || !Read(')'))
        {
            return false;
        }

        _output.Append(')');
        _isMultiline = isMultiline;
        _matchesLineBreaks = matchesLineBreaks;
        return true;
    }

    private bool ReadGroupStart()
    {
        if (Read("?:"))
        {
            _output.Append("(?:");
            return true;
        }

        if (Read("?<"))
        {
            _openedGroupCount++;
            _output.Append(CultureInfo.InvariantCulture, $"(?<g{_openedGroupCount}>");
            return ReadUntil('>', out var name) && IsGroupName(name);
        }

        if (Read('?'))
        {
            return ReadModifiers();
        }

        // .NET would count the groups with a name after all others, so every group gets a name
        // here.
        _openedGroupCount++;
        _output.Append(CultureInfo.InvariantCulture, $"(?<g{_openedGroupCount}>");
        return true;
    }

    private static bool IsGroupName(string name)
    {
        var isFirst = true;
        foreach (var character in name.EnumerateRunes())
        {
            var isValid = Rune.IsLetter(character) || character.Value is '$' or '_' || (!isFirst && Rune.IsLetterOrDigit(character));
            if (!isValid)
            {
                return false;
            }

            isFirst = false;
        }

        return true;
    }

    // For a group such as "(?i-s:…)".
    private bool ReadModifiers()
    {
        if (!ReadUntil(':', out var text))
        {
            return false;
        }

        var parts = text.Split('-');
        if (parts.Length > 2 || text is "-" || text.AsSpan().ContainsAnyExcept("ims-"))
        {
            return false;
        }

        var letters = text.Replace("-", "", StringComparison.Ordinal);
        if (new HashSet<char>(letters).Count != letters.Length)
        {
            return false;
        }

        var removed = parts.Length > 1
            ? parts[1]
            : "";
        _isMultiline = (_isMultiline || parts[0].Contains('m')) && !removed.Contains('m');
        _matchesLineBreaks = (_matchesLineBreaks || parts[0].Contains('s')) && !removed.Contains('s');
        if (parts[0].Contains('i'))
        {
            _output.Append("(?i:");
        }
        else
        {
            var groupStart = removed.Contains('i')
                ? "(?-i:"
                : "(?:";
            _output.Append(groupStart);
        }

        return true;
    }

    private bool ReadQuantifier()
    {
        switch (Next)
        {
            case '*' or '+' or '?':
                _output.Append(Next);
                _position++;
                break;
            case '{':
                _position++;
                if (!ReadUntil('}', out var text) || !AppendLimits(text))
                {
                    return false;
                }

                break;
            default:
                return true;
        }

        if (Read('?'))
        {
            _output.Append('?');
        }

        return Next is not ('*' or '+' or '?' or '{') || IsAtEnd;
    }

    private bool AppendLimits(string text)
    {
        var parts = text.Split(',');
        if (parts.Length > 2 || !ReadLimit(parts[0], out var minimum))
        {
            return false;
        }

        _output.Append(CultureInfo.InvariantCulture, $"{{{minimum}");
        if (parts.Length == 2)
        {
            _output.Append(',');
            if (parts[1] is not "")
            {
                if (!ReadLimit(parts[1], out var maximum) || maximum < minimum)
                {
                    return false;
                }

                _output.Append(CultureInfo.InvariantCulture, $"{maximum}");
            }
        }

        _output.Append('}');
        return true;
    }

    // No text is longer than the largest number.
    private static bool ReadLimit(string text, out int limit)
    {
        limit = 0;
        if (text is "" || text.AsSpan().ContainsAnyExceptInRange('0', '9'))
        {
            return false;
        }

        if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out limit))
        {
            limit = int.MaxValue;
        }

        return true;
    }

    private bool ReadEscape()
    {
        if (Next is >= '1' and <= '9')
        {
            var start = _position;
            while (char.IsAsciiDigit(Next))
            {
                _position++;
            }

            return int.TryParse(_pattern.AsSpan(start, _position - start), NumberStyles.None, CultureInfo.InvariantCulture, out var number)
                && number <= _groupCount
                && AppendReferences([number]);
        }

        if (Read("k<"))
        {
            return ReadUntil('>', out var name) && _groupNames.TryGetValue(name, out var numbers) && AppendReferences(numbers);
        }

        return ReadCharacterClass(out var set)
            ? set is not null && Append(set)
            : ReadCharacterEscape(out var character) && Append(character);
    }

    // A group that has not matched anything counts as an empty text in JavaScript. In .NET, it
    // would never match.
    private bool AppendReferences(List<int> numbers)
    {
        foreach (var number in numbers)
        {
            _output.Append(CultureInfo.InvariantCulture, $"(?(g{number})\\k<g{number}>)");
        }

        return true;
    }

    // The part after the backslash. The result is false if it is something else, and the set is
    // null if it is not valid.
    private bool ReadCharacterClass(out PatternSet? set)
    {
        var characters = Next switch
        {
            'd' => CodePointSet.Digits,
            'D' => CodePointSet.Digits.Invert(),
            'w' => CodePointSet.WordCharacters,
            'W' => CodePointSet.WordCharacters.Invert(),
            's' => CodePointSet.WhiteSpace,
            'S' => CodePointSet.WhiteSpace.Invert(),
            _ => null,
        };
        if (characters is not null)
        {
            _position++;
            set = new PatternSet(characters);
            return true;
        }

        set = null;
        if (Next is not ('p' or 'P'))
        {
            return false;
        }

        var isInverted = Next is 'P';
        _position++;
        if (Read('{') && ReadUntil('}', out var name) && UnicodeProperties.Find(name) is { } property)
        {
            var propertyCharacters = isInverted
                ? property.Invert()
                : property;
            set = new PatternSet(propertyCharacters);
        }

        return true;
    }

    // The part after the backslash.
    private bool ReadCharacterEscape(out int character)
    {
        character = 0;
        if (IsAtEnd)
        {
            return false;
        }

        var letter = Next;
        _position++;
        switch (letter)
        {
            case 't':
                character = '\t';
                return true;
            case 'n':
                character = '\n';
                return true;
            case 'v':
                character = '\v';
                return true;
            case 'f':
                character = '\f';
                return true;
            case 'r':
                character = '\r';
                return true;
            case '0':
                return !char.IsAsciiDigit(Next) || IsAtEnd;
            case 'c':
                character = Next & LastControlCharacter;
                _position++;
                return _position <= _pattern.Length && char.IsAsciiLetter(_pattern[_position - 1]);
            case 'x':
                return ReadHexadecimal(2, out character);
            case 'u':
                return ReadUnicodeEscape(out character);
            default:
                character = letter;
                return SyntaxCharacters.Contains(letter, StringComparison.Ordinal);
        }
    }

    private bool ReadUnicodeEscape(out int character)
    {
        if (Read('{'))
        {
            character = 0;
            return ReadUntil('}', out var digits)
                && !digits.AsSpan().ContainsAnyExcept("0123456789abcdefABCDEF")
                && int.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out character)
                && character is >= 0 and <= LastCodePoint;
        }

        if (!ReadHexadecimal(4, out character))
        {
            return false;
        }

        // Two escapes in a row can be the halves of one character.
        var start = _position;
        if (char.IsHighSurrogate((char)character) && Read("\\u") && ReadHexadecimal(4, out var low) && char.IsLowSurrogate((char)low))
        {
            character = char.ConvertToUtf32((char)character, (char)low);
        }
        else
        {
            _position = start;
        }

        return true;
    }

    private bool ReadHexadecimal(int digitCount, out int character)
    {
        character = 0;
        if (_position + digitCount > _pattern.Length
            || !int.TryParse(_pattern.AsSpan(_position, digitCount), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out character))
        {
            return false;
        }

        _position += digitCount;
        return true;
    }

    // Everything between square brackets, which can contain other sets.
    private bool ReadSet(out PatternSet set)
    {
        set = new PatternSet();
        if (!Read('[') || _depth >= _maximumDepth)
        {
            return false;
        }

        _depth++;
        var isInverted = Read('^');
        if (Read(']'))
        {
            _depth--;
            if (isInverted)
            {
                set.Invert();
            }

            return true;
        }

        if (!ReadOperand(out var first, out _))
        {
            return false;
        }

        set.Unite(first);
        var isValid = Next switch
        {
            '-' when IsNext("--") => ReadOperands("--", set.Subtract),
            '&' when IsNext("&&") => ReadOperands("&&", set.Intersect),
            _ => ReadUnion(set),
        };
        _depth--;
        if (!isValid || (isInverted && set.HasWords))
        {
            return false;
        }

        if (isInverted)
        {
            set.Invert();
        }

        return true;
    }

    private bool IsNext(string text)
    {
        return _pattern.AsSpan(_position).StartsWith(text);
    }

    private bool ReadOperands(string sign, Action<PatternSet> apply)
    {
        while (Read(sign))
        {
            // The end of a range looks like an operand, but is not possible here.
            if (!ReadOperand(out var operand, out var isRange) || isRange)
            {
                return false;
            }

            apply(operand);
        }

        return Read(']');
    }

    private bool ReadUnion(PatternSet set)
    {
        while (!Read(']'))
        {
            if (IsAtEnd || !ReadOperand(out var operand, out _))
            {
                return false;
            }

            set.Unite(operand);
        }

        return true;
    }

    // A character, a range of characters, a class such as "\d", another set or a list of words.
    private bool ReadOperand(out PatternSet operand, out bool isRange)
    {
        isRange = false;
        operand = new PatternSet();
        if (Next is '[')
        {
            return ReadSet(out operand);
        }

        if (Read("\\q{"))
        {
            return ReadWords(operand);
        }

        if (Next is '\\')
        {
            _position++;
            if (ReadCharacterClass(out var characterClass))
            {
                operand = characterClass ?? operand;
                return characterClass is not null;
            }

            _position--;
        }

        if (!ReadSetCharacter(out var first))
        {
            return false;
        }

        var last = first;
        if (Next is '-' && !IsNext("--"))
        {
            _position++;
            isRange = true;
            if (!ReadSetCharacter(out last) || last < first)
            {
                return false;
            }
        }

        operand = new PatternSet(CodePointSet.Create(first, last));
        return true;
    }

    private bool ReadWords(PatternSet words)
    {
        var word = new StringBuilder();
        while (!IsAtEnd)
        {
            if (Next is '|' or '}')
            {
                var isEnd = Next is '}';
                _position++;
                words.AddWord(word.ToString());
                word.Clear();
                if (isEnd)
                {
                    return true;
                }
            }
            else if (ReadSetCharacter(out var character))
            {
                var text = character is >= char.MinValue and <= char.MaxValue
                    ? ((char)character).ToString()
                    : char.ConvertFromUtf32(character);
                word.Append(text);
            }
            else
            {
                return false;
            }
        }

        return false;
    }

    private bool ReadSetCharacter(out int character)
    {
        if (Read('\\'))
        {
            if (Read('b'))
            {
                character = '\b';
                return true;
            }

            if (!IsAtEnd && ReservedPunctuation.Contains(Next, StringComparison.Ordinal))
            {
                character = Next;
                _position++;
                return true;
            }

            return ReadCharacterEscape(out character);
        }

        if (!ReadCodePoint(out character) || character > char.MaxValue)
        {
            return character > char.MaxValue;
        }

        // Two equal signs in a row are reserved for new operators.
        var isDouble = Next == character && DoublePunctuation.Contains((char)character, StringComparison.Ordinal);
        return !isDouble && !SetSyntaxCharacters.Contains((char)character, StringComparison.Ordinal);
    }
}
