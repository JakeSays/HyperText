namespace HyperText.Parsing;

/// <summary>
/// Whether the parser has processed all of the markup. The tree is valid in every case.
/// </summary>
public enum HtmlParseOutcome
{
    /// <summary>The tree contains everything.</summary>
    Complete,

    /// <summary>
    /// The tree has <see cref="HtmlParserOptions.MaximumNodeCount" /> nodes, and the rest of the
    /// markup is missing.
    /// </summary>
    NodeLimitReached,

    /// <summary>
    /// The markup has <see cref="HtmlParserOptions.MaximumOpenElementCount" /> elements that are
    /// open at the same time, and the rest is missing.
    /// </summary>
    OpenElementLimitReached,

    /// <summary>The caller canceled the operation, and the rest of the markup is missing.</summary>
    Canceled,
}
