namespace HyperText.Editing.Email;

/// <summary>What happens to the CSS of the original in a reply or a forwarded message.</summary>
public enum QuotedCss
{
    /// <summary>
    /// The CSS that applies at the moment is inlined into <c>style</c> attributes, and hidden
    /// elements are removed. Media queries are lost, so the quote does not adapt to the size of the
    /// window anymore.
    /// </summary>
    Override,

    /// <summary>
    /// The <c>style</c> elements stay with their media queries, and so do hidden elements. The
    /// selectors only match inside of the quote. The user does not see the hidden text, and can
    /// pass it on by accident.
    /// </summary>
    KeepOriginal,
}
