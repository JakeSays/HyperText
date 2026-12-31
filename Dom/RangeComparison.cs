namespace HyperText.Dom;

/// <summary>
/// Which ends of two ranges to compare. The first word is about the argument, the last about the
/// range itself.
/// </summary>
public enum RangeComparison
{
    /// <summary>The start of the argument with the start of the range.</summary>
    StartToStart,

    /// <summary>The start of the argument with the end of the range.</summary>
    StartToEnd,

    /// <summary>The end of the argument with the end of the range.</summary>
    EndToEnd,

    /// <summary>The end of the argument with the start of the range.</summary>
    EndToStart,
}
