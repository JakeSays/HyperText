namespace HyperText.Painting.Loading;

/// <summary>
/// Whether a control displays all of a document, or whether its pages for printing contain
/// everything.
/// </summary>
public enum LoadOutcome
{
    /// <summary>Everything is there.</summary>
    Complete,

    /// <summary>The document exceeds one of the limits, and the rest of it is missing.</summary>
    Incomplete,

    /// <summary>The preparation lasted too long, so the result is empty.</summary>
    TimedOut,

    /// <summary>
    /// The application canceled the preparation, or loaded another document before this one was
    /// ready.
    /// </summary>
    Canceled,
}
