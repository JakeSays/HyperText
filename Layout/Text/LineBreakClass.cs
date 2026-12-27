namespace Std.Html.Layout.Text;

// The line breaking classes of Unicode that matter for the property "word-break".
internal enum LineBreakClass : byte
{
    // Any other class
    Other,
    Alphabetic,
    Ambiguous,
    BreakAfter,
    ClosePunctuation,
    CloseParenthesis,
    CombiningMark,

    // A script such as Thai, where only a dictionary tells the words apart.
    ComplexContext,
    Exclamation,
    HebrewLetter,
    Hyphen,
    Ideographic,
    InfixNumeric,
    Numeric,
    OpenPunctuation,
    PostfixNumeric,
    PrefixNumeric,
    BreakSymbol,
}
