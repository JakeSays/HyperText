using System;

namespace HyperText.Css;

/// <summary>The limits of the CSS parser.</summary>
public sealed class CssParserOptions
{
    private const int DefaultMaximumBlockDepth = 128;
    private const int DefaultMaximumMathDepth = 100;

    internal static readonly CssParserOptions Default = new();

    /// <summary>
    /// How many blocks and functions can be inside of each other. A block beyond that counts as
    /// empty.
    /// </summary>
    /// <remarks>
    /// Each level needs space on the stack, so a very large value makes it possible to end the
    /// process.
    /// </remarks>
    public int MaximumBlockDepth { get; }

    /// <summary>
    /// How many parentheses and functions can be inside of each other in a calculation such as
    /// <c>calc()</c>. A calculation beyond that is not valid.
    /// </summary>
    /// <remarks>Browsers based on Chromium use 100.</remarks>
    public int MaximumMathDepth { get; }

    /// <summary>Creates options. Every value that is left out has its default.</summary>
    /// <param name="maximumBlockDepth">
    /// The number of blocks inside of each other, which is at least 1.
    /// </param>
    /// <param name="maximumMathDepth">
    /// The number of levels in a calculation, which is at least 1.
    /// </param>
    public CssParserOptions(int maximumBlockDepth = DefaultMaximumBlockDepth, int maximumMathDepth = DefaultMaximumMathDepth)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maximumBlockDepth, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(maximumMathDepth, 1);
        MaximumBlockDepth = maximumBlockDepth;
        MaximumMathDepth = maximumMathDepth;
    }
}
