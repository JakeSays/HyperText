using System;
using System.Globalization;

namespace Std.Html.Layout.Text;

// Finds the places where the lines of a text can end.
internal sealed class LineBreakFinder
{
    private const char SoftHyphen = '\u00AD';
    private const char Hyphen = '\u2010';
    private const char EnDash = '\u2013';
    private const char NoBreakSpace = '\u00A0';
    private const char NarrowNoBreakSpace = '\u202F';

    // The combining marks start here. Below, each character stands for itself.
    private const char FirstMark = '\u0300';
    private const char FirstIdeograph = '\u4E00';
    private const char LastIdeograph = '\u9FFF';

    private readonly string _text;
    private string _language = "";
    private int _start;

    // Two breaks of the Unicode rules without another one between them. The second is negative if there is no result yet.
    private int _ruleBreak;
    private int _nextRuleBreak = -1;

    // Text before this position does not matter.
    public int Start
    {
        get => _start;
        set
        {
            if (_start != value)
            {
                _start = value;
                _nextRuleBreak = -1;
            }
        }
    }

    public WordBreakMode Mode { get; set; }

    public LineBreakStrictness Strictness { get; private set; }

    // Whether each of several spaces allows a break, for "white-space: break-spaces".
    public bool BreaksAfterEverySpace { get; set; }

    // Whether soft hyphens do not allow a break, for "hyphens: none".
    public bool IgnoresSoftHyphens { get; set; }

    public LineBreakFinder(string text)
    {
        _text = text;
    }

    public static bool IsBreakableSpace(char character)
    {
        return character is ' ' or '\t' or '\n';
    }

    public void SetLanguage(string language, LineBreakStrictness strictness)
    {
        if (_language == language && Strictness == strictness)
        {
            return;
        }

        _language = language;
        Strictness = strictness;
        _nextRuleBreak = -1;
    }

    // Whether a line can start at the position.
    public bool IsBreakable(int position)
    {
        return FindNext(position, Math.Min(position + 1, _text.Length)) == position;
    }

    // The first position from this one on where a line can start.
    public int FindNext(int position)
    {
        return FindNext(position, _text.Length);
    }

    public int FindNext(int position, int length)
    {
        return Mode is WordBreakMode.BreakCharacter
            ? FindNextCharacter(position)
            : FindNextRule(position, length);
    }

    public int FindPrevious(int position, int minimum)
    {
        var index = Math.Min(position, _text.Length);
        while (index > minimum && !IsBreakable(index))
        {
            index--;
        }

        return Math.Max(index, minimum);
    }

    private static bool IsOtherSpace(char character)
    {
        return character is not ' ' and not NoBreakSpace and not NarrowNoBreakSpace
            && CharUnicodeInfo.GetUnicodeCategory(character) is UnicodeCategory.SpaceSeparator;
    }

    private static LineBreakClass FindClass(char previous, char character)
    {
        // Internet Explorer had this exception.
        if (character == '+')
        {
            return LineBreakClass.Alphabetic;
        }

        return char.IsSurrogatePair(previous, character)
            ? LineBreakClasses.Find(char.ConvertToUtf32(previous, character))
            : LineBreakClasses.Find(character);
    }

    // Whether "word-break: keep-all" forbids a break between two characters.
    private static bool IsKeepAllPair(char beforePrevious, char previous, char character)
    {
        var isMark = CharUnicodeInfo.GetUnicodeCategory(previous) is
            UnicodeCategory.NonSpacingMark or
            UnicodeCategory.SpacingCombiningMark or
            UnicodeCategory.EnclosingMark;
        var relevant = isMark
            ? beforePrevious
            : previous;
        return IsWordCharacter(relevant) && IsWordCharacter(character);
    }

    private static bool IsWordCharacter(char character)
    {
        return (char.IsLetter(character) || char.IsNumber(character))
            && LineBreakClasses.Find(character) is not LineBreakClass.ComplexContext;
    }

    // Finds the end of the visible character at the position, or the position itself if one starts there.
    private int FindNextCharacter(int position)
    {
        if (position >= _text.Length)
        {
            return _text.Length;
        }

        var index = Math.Max(position, Start);
        while (index > Start && !(_text[index] < FirstMark && _text[index - 1] < FirstMark && _text[index - 1] != '\r'))
        {
            index--;
        }

        while (index < position || index == Start)
        {
            index += StringInfo.GetNextTextElementLength(_text.AsSpan(index));
        }

        return index;
    }

    private int FindNextRule(int position, int length)
    {
        var beforePrevious = position > Start + 1
            ? _text[position - 2]
            : '\0';
        var previous = position > Start
            ? _text[position - 1]
            : '\0';
        var previousClass = Mode is WordBreakMode.BreakAll
            ? FindClass(beforePrevious, previous)
            : LineBreakClass.Other;
        for (var i = position; i < length; i++)
        {
            var current = _text[i];
            if (BreaksAfterEverySpace)
            {
                if (IsBreakableSpace(previous) || IsOtherSpace(previous))
                {
                    return i;
                }

                if ((IsBreakableSpace(current) || IsOtherSpace(current)) && i + 1 < length)
                {
                    return i + 1;
                }
            }
            else if (IsBreakableSpace(current))
            {
                beforePrevious = previous;
                previous = current;
                continue;
            }
            else if (IsBreakableSpace(previous))
            {
                return i;
            }

            var isPairBreakable = LineBreakPairs.IsBreakable(beforePrevious, previous, current, IgnoresSoftHyphens);
            if (isPairBreakable == true)
            {
                return i;
            }

            if (Mode is WordBreakMode.BreakAll && !char.IsHighSurrogate(current))
            {
                var currentClass = FindClass(previous, current);
                if (IsLooseHyphen(previousClass, current) || LineBreakPairs.IsBreakAllPair(previousClass, currentClass, current, Strictness))
                {
                    return i > position && char.IsLowSurrogate(current)
                        ? i - 1
                        : i;
                }

                if (currentClass is not LineBreakClass.CombiningMark)
                {
                    previousClass = currentClass;
                }
            }

            var isKept = Mode is WordBreakMode.KeepAll && IsKeepAllPair(beforePrevious, previous, current);
            if (isPairBreakable is null && !isKept && i > Start && FollowsRule(i))
            {
                return i;
            }

            beforePrevious = previous;
            previous = current;
        }

        return length;
    }

    private bool IsLooseHyphen(LineBreakClass previousClass, char current)
    {
        return Strictness is LineBreakStrictness.Loose
            && current is Hyphen or EnDash
            && previousClass is LineBreakClass.Numeric or LineBreakClass.Alphabetic or LineBreakClass.ComplexContext or LineBreakClass.Ideographic;
    }

    // Whether the rules of Unicode allow a break at the position.
    private bool FollowsRule(int position)
    {
        var isKnown = _nextRuleBreak >= 0 && _ruleBreak < position;
        if (isKnown && position <= _nextRuleBreak)
        {
            return position == _nextRuleBreak;
        }

        var rules = LineBreakPairs.RuleSets.Find(_language, Strictness);
        var text = _text.AsSpan(Start);
        _ruleBreak = isKnown
            ? _nextRuleBreak
            : FindCertainBreak(position);
        while (true)
        {
            _nextRuleBreak = rules.FindNext(text, _ruleBreak - Start, out _) + Start;
            while (IgnoresSoftHyphens && _nextRuleBreak < _text.Length && _text[_nextRuleBreak - 1] == SoftHyphen)
            {
                _nextRuleBreak = rules.FindNext(text, _nextRuleBreak - Start, out _) + Start;
            }

            if (_nextRuleBreak >= position)
            {
                return _nextRuleBreak == position;
            }

            _ruleBreak = _nextRuleBreak;
        }
    }

    // Goes back to a place that is a break in all contexts: a space between western letters, or between two ideographs.
    private int FindCertainBreak(int position)
    {
        var index = position - 1;
        while (index > Start)
        {
            var current = _text[index];
            var previous = _text[index - 1];
            var isBetweenIdeographs = current is >= FirstIdeograph and <= LastIdeograph && previous is >= FirstIdeograph and <= LastIdeograph;
            var isAfterSpace = previous == ' '
                && char.IsAsciiLetterOrDigit(current)
                && index - 1 > Start
                && char.IsAsciiLetterOrDigit(_text[index - 2]);
            if (isBetweenIdeographs || isAfterSpace)
            {
                return index;
            }

            index--;
        }

        return Start;
    }
}
