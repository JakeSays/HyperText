namespace Std.Html.Layout.Inline;

internal enum LineItemKind : byte
{
    // The line itself, followed by its content
    Line,
    Text,

    // Text that is not in the document: a hyphen or an ellipsis
    GeneratedText,

    // An inline element, an image, a floating box, or any other box
    Box,
}
