namespace HyperText.Utilities.Formatting;

// The kinds of text in a style sheet that have a color or a place of their own
internal enum StylePartKind
{
    WhiteSpace,
    Comment,

    // "<!--", "-->", "<![CDATA[" and "]]>" around a style sheet
    Frame,
    AtKeyword,
    Selector,
    Property,

    // The colon after a property
    PropertyEnd,
    Value,
    String,
    Number,
    BlockStart,
    BlockEnd,

    // The semicolon after a declaration or a rule
    StatementEnd,
}
