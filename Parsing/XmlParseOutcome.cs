namespace HyperText.Parsing;

/// <summary>
/// Whether the parser has processed all of the markup. The tree can be used in every case.
/// </summary>
public enum XmlParseOutcome
{
    /// <summary>The tree contains everything. There can still be an error in a namespace.</summary>
    Complete,

    /// <summary>
    /// The markup breaks the rules of XML. Everything after the error is missing.
    /// </summary>
    Invalid,

    /// <summary>
    /// The tree has <see cref="XmlParserOptions.MaximumNodeCount" /> nodes, and the rest of the
    /// markup is missing.
    /// </summary>
    NodeLimitReached,

    /// <summary>
    /// The entities contain more than <see cref="XmlParserOptions.MaximumExpandedLength" />
    /// characters, and the rest of the markup is missing.
    /// </summary>
    EntityLimitReached,

    /// <summary>The caller canceled the operation, and the rest of the markup is missing.</summary>
    Canceled,
}
