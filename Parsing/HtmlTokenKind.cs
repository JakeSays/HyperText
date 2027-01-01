namespace HyperText.Parsing;

/// <summary>The kinds of tokens that <see cref="HtmlTokenizer" /> reads.</summary>
public enum HtmlTokenKind
{
    /// <summary>
    /// The token is empty. <see cref="HtmlTokenizer.ReadToken" /> never returns it.
    /// </summary>
    None,

    /// <summary>A doctype, such as <c>&lt;!DOCTYPE html&gt;</c>.</summary>
    Doctype,

    /// <summary>A start tag with its attributes.</summary>
    StartTag,

    /// <summary>An end tag. It can have attributes, but browsers ignore them.</summary>
    EndTag,

    /// <summary>
    /// A comment. Damaged markup becomes a comment as well, for example <c>&lt;!x&gt;</c>.
    /// </summary>
    Comment,

    /// <summary>
    /// The text between two other tokens. Character references are already replaced.
    /// </summary>
    Text,

    /// <summary>A processing instruction, such as <c>&lt;?name data?&gt;</c>.</summary>
    ProcessingInstruction,

    /// <summary>The end of the text. An unfinished tag before it is not a token.</summary>
    EndOfFile,
}
