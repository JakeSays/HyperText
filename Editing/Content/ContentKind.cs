namespace HyperText.Editing.Content;

// What a node means for editing
internal enum ContentKind
{
    // Nothing that the user sees, for example a comment, a style sheet, or an element with
    // "display: none"
    Hidden,

    Text,

    // The element "br"
    LineBreak,

    // An element that counts as one character of a line, such as an image or a form field
    Symbol,

    // The same as a paragraph of its own, such as "hr"
    BlockSymbol,

    // An element that is a part of a line together with its content, such as "b"
    Inline,

    // An element that starts and ends paragraphs
    Block,
}
