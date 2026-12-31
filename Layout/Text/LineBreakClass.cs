namespace HyperText.Layout.Text;

// The line breaking classes of Unicode that matter for the properties "word-break" and "hyphens".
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

    // A script such as Thai, where finding the words requires a dictionary.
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
    Quotation,
    BreakSymbol,
}
