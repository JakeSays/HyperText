namespace HyperText.Parsing;

/// <summary>How <see cref="HtmlTokenizer" /> reads the content of an element.</summary>
public enum HtmlTextMode
{
    /// <summary>Tags, comments and text, as in most elements.</summary>
    Markup,

    /// <summary>
    /// Text with character references such as <c>&amp;amp;</c>, as in <c>title</c> and
    /// <c>textarea</c>.
    /// </summary>
    EscapableText,

    /// <summary>
    /// Text in which every character stands for itself, as in <c>style</c>, <c>iframe</c>,
    /// <c>xmp</c>, <c>noembed</c> and <c>noframes</c>.
    /// </summary>
    RawText,

    /// <summary>
    /// The content of <c>script</c>. Every character stands for itself, and a comment can contain
    /// <c>&lt;/script&gt;</c> if a start tag precedes it there.
    /// </summary>
    Script,

    /// <summary>Everything up to the end is text, as after <c>plaintext</c>.</summary>
    PlainText,
}
