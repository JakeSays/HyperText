namespace HyperText.Layout.Decorations;

// What an item of a line means for the lines below, above and through the texts beside it
internal enum DecoratedTextKind
{
    // The item does not have any influence, for example an inline element.
    None,
    Text,
    LineBreak,

    // A hyphen or an ellipsis. It has the line of its text, but does not count as a part of the
    // series.
    GeneratedText,

    // An image or another box in the line, which ends the series
    Box,
}
