namespace HyperText.Editing.Email;

/// <summary>What the Enter key does inside of a quoted message.</summary>
public enum EnterInQuote
{
    /// <summary>It splits the quote at once, so that the user can add a comment.</summary>
    SplitQuote,

    /// <summary>
    /// It starts a new line inside of the quote. A second one on this empty line splits the quote.
    /// </summary>
    StayInQuote,
}
