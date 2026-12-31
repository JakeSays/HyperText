using System.Threading;

namespace HyperText.Layout.Text;

// Finds out whether a line can end between two characters, as far as the other characters do not
// matter. For western letters and signs, browsers follow their own tradition instead of the Unicode
// standard.
internal static class LineBreakPairs
{
    private const char FirstVisibleCharacter = '!';
    private const char LastAsciiCharacter = '\u007F';
    private const char LastTableCharacter = '\u00FF';
    private const char NextLine = '\u0085';
    private const char SoftHyphen = '\u00AD';
    private const char Apostrophe = '\u2019';
    private const char VerticalBar = '|';
    private const int TableSize = LastTableCharacter - FirstVisibleCharacter + 1;
    private const byte KeptPair = 1;
    private const byte BreakablePair = 2;

    private static readonly ThreadLocal<LineBreakRuleSets> SharedRules = new(() => new LineBreakRuleSets());

    // The results for characters below U+0100. Zero stands for a pair whose result is not known
    // yet.
    private static readonly byte[] Table = new byte[TableSize * TableSize];

    public static LineBreakRuleSets RuleSets => SharedRules.Value!;

    // The result is null if the pair alone is not enough.
    public static bool? IsBreakable(char beforePrevious, char previous, char current, bool ignoresSoftHyphens)
    {
        if (previous < FirstVisibleCharacter || current < FirstVisibleCharacter)
        {
            return false;
        }

        if (previous == '-')
        {
            if (current > LastAsciiCharacter)
            {
                return null;
            }

            // A hyphen before a number can be a minus.
            if (char.IsAsciiDigit(current))
            {
                return char.IsAsciiLetterOrDigit(beforePrevious);
            }
        }

        if (previous <= LastTableCharacter && current <= LastTableCharacter)
        {
            return !(ignoresSoftHyphens && previous == SoftHyphen) && IsTablePairBreakable(previous, current);
        }

        // The apostrophe is common in English.
        var isApostrophePair = (current == Apostrophe && previous <= LastTableCharacter && previous != NextLine)
            || (previous == Apostrophe && current <= LastTableCharacter);
        return isApostrophePair
            ? false
            : null;
    }

    // Whether "word-break: break-all" allows a break in addition to the usual ones.
    public static bool IsBreakAllPair(LineBreakClass previous, LineBreakClass current, char character, LineBreakStrictness strictness)
    {
        var isAfterText = previous is
            LineBreakClass.Ambiguous or
            LineBreakClass.Alphabetic or
            LineBreakClass.BreakAfter or
            LineBreakClass.Numeric or
            LineBreakClass.ComplexContext or
            LineBreakClass.BreakSymbol or
            LineBreakClass.HebrewLetter;
        var isAfterClosing = previous is
            LineBreakClass.ClosePunctuation or
            LineBreakClass.CloseParenthesis or
            LineBreakClass.Exclamation or
            LineBreakClass.InfixNumeric or
            LineBreakClass.PostfixNumeric;
        if (current is LineBreakClass.Numeric && previous is LineBreakClass.Hyphen)
        {
            return true;
        }

        if (current is
            LineBreakClass.Ambiguous or
            LineBreakClass.Alphabetic or
            LineBreakClass.HebrewLetter or
            LineBreakClass.Hyphen or
            LineBreakClass.Numeric)
        {
            return isAfterText || isAfterClosing;
        }

        if (current is LineBreakClass.BreakAfter)
        {
            return (isAfterText || isAfterClosing) && (character == VerticalBar || strictness is LineBreakStrictness.Loose);
        }

        if (current is LineBreakClass.OpenPunctuation)
        {
            return isAfterText;
        }

        if (current is LineBreakClass.ComplexContext)
        {
            return isAfterText || previous is LineBreakClass.CloseParenthesis;
        }

        if (current is LineBreakClass.PrefixNumeric)
        {
            return isAfterText || (isAfterClosing && previous is not LineBreakClass.InfixNumeric);
        }

        return current is LineBreakClass.PostfixNumeric
            && previous is LineBreakClass.Exclamation or LineBreakClass.PostfixNumeric or LineBreakClass.PrefixNumeric;
    }

    private static bool IsTablePairBreakable(char previous, char current)
    {
        var index = ((previous - FirstVisibleCharacter) * TableSize) + current - FirstVisibleCharacter;
        if (Table[index] != 0)
        {
            return Table[index] == BreakablePair;
        }

        bool isBreakable;
        if (previous <= LastAsciiCharacter && current <= LastAsciiCharacter)
        {
            isBreakable = IsAsciiPairBreakable(previous, current);
        }
        else
        {
            var rules = RuleSets.Find("", LineBreakStrictness.Default, false);
            isBreakable = rules.FindNext([previous, current], 0, out _) == 1;
        }

        Table[index] = isBreakable
            ? BreakablePair
            : KeptPair;
        return isBreakable;
    }

    // These rules come from old browsers.
    private static bool IsAsciiPairBreakable(char previous, char current)
    {
        // Letters, digits and these signs never allow a break after them.
        var isPreviousKept = char.IsAsciiLetterOrDigit(previous)
            || previous is '$' or '\'' or '(' or '/' or '<' or '@' or '[' or '^' or '_' or '`' or '{' or LastAsciiCharacter;
        var isCurrentKept = current is '!' or ')' or ',' or '.' or '/' or ':' or ';' or '?' or ']' or '}';
        if (isPreviousKept || isCurrentKept)
        {
            return false;
        }

        return previous switch
        {
            '-' => current is not '$' and not (>= '0' and <= '9'),
            '?' => current is not '"' and not '\'',
            _ => current is '(' or '<' or '[' or '{',
        };
    }
}
