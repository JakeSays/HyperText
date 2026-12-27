using System;

namespace Std.Html.Style;

/// <summary>The limits of the style engine.</summary>
public sealed class StyleOptions
{
    private const int DefaultMaximumVariableLength = 65_536;
    private const int DefaultMaximumVisitCount = 10_000_000;

    /// <summary>The options with the default of every value.</summary>
    public static StyleOptions Default { get; } = new();

    /// <summary>
    /// How many characters the value of a property can have after functions such as <c>var()</c> were replaced. A longer value
    /// is not valid.
    /// </summary>
    /// <remarks>A few variables that contain each other several times can expand to gigabytes.</remarks>
    public int MaximumVariableLength { get; }

    /// <summary>
    /// How many elements the selector <c>:has()</c> can visit in one document. After that, it does not match anymore.
    /// </summary>
    public int MaximumVisitCount { get; }

    /// <summary>Creates options. Every value that is left out has its default.</summary>
    /// <param name="maximumVariableLength">The number of characters, which is at least 1.</param>
    /// <param name="maximumVisitCount">The number of elements, which is at least 0.</param>
    public StyleOptions(int maximumVariableLength = DefaultMaximumVariableLength, int maximumVisitCount = DefaultMaximumVisitCount)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maximumVariableLength, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(maximumVisitCount);
        MaximumVariableLength = maximumVariableLength;
        MaximumVisitCount = maximumVisitCount;
    }
}
