namespace HyperText.Layout.Inline;

internal enum LineItemKind : byte
{
    // The line itself, followed by its content
    Line,

    // The annotations of a line at the same place, followed by their content. They are inside of
    // the line, after everything else.
    Annotation,
    Text,

    // Text that is not in the document: a hyphen or an ellipsis
    GeneratedText,

    // An inline element, an image, a floating box, or any other box
    Box,
}
