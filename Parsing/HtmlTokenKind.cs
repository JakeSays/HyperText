namespace HyperText.Parsing;

internal enum HtmlTokenKind
{
    // The token is empty, because the tokenizer has not started it yet.
    None,
    Doctype,
    StartTag,
    EndTag,
    Comment,
    Text,
    ProcessingInstruction,
    EndOfFile,
}
