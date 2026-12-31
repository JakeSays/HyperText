namespace HyperText.Dom;

/// <summary>
/// How closely a document is displayed the way browsers did before the web standards.
/// </summary>
public enum DocumentMode
{
    /// <summary>The document follows the standards.</summary>
    NoQuirks,

    /// <summary>
    /// The document follows the standards, except for the height of table cells with images.
    /// </summary>
    LimitedQuirks,

    /// <summary>
    /// The document needs the old behavior. This includes every message that lacks a doctype.
    /// </summary>
    Quirks,
}
