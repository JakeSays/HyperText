namespace HyperText.Editing.Tests.Standard;

// What is different first between two messages, in the order of importance
internal enum MessageDifference
{
    None,
    Text,
    Paragraphs,
    Blocks,
    Formats,
    Selection,
}
