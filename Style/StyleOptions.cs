using System;

namespace HyperText.Style;

/// <summary>The limits of the style engine.</summary>
public sealed class StyleOptions
{
    private const int DefaultMaximumVariableLength = 65_536;
    private const int DefaultMaximumVisitCount = 10_000_000;
    private const int DefaultMaximumFunctionCallCount = 1000;
    private const int DefaultMaximumAnimatedElementCount = 1000;
    private const int DefaultMaximumInterpolatedPartCount = 10_000;
    private const int DefaultMaximumImportDepth = 32;
    private const int DefaultMaximumCachedStyleCount = 10_000;

    /// <summary>The options with the default of every value.</summary>
    public static StyleOptions Default { get; } = new();

    /// <summary>
    /// How many characters the value of a property can have after functions such as <c>var()</c>
    /// were replaced. A longer value is not valid.
    /// </summary>
    /// <remarks>
    /// A few variables that contain each other several times can expand to gigabytes.
    /// </remarks>
    public int MaximumVariableLength { get; }

    /// <summary>
    /// How many elements the selector <c>:has()</c> can visit in one document. After that, it does
    /// not match anymore.
    /// </summary>
    public int MaximumVisitCount { get; }

    /// <summary>
    /// How often the values of a single element can use functions from <c>@function</c> rules.
    /// After that, such a value is not valid.
    /// </summary>
    /// <remarks>
    /// Functions that use each other several times can lead to billions of calls.
    /// </remarks>
    public int MaximumFunctionCallCount { get; }

    /// <summary>
    /// How many elements can have animations or transitions of a style sheet at the same time. All
    /// others look as if their animations were finished.
    /// </summary>
    /// <remarks>
    /// Each animation needs time for every frame, so very many of them would slow down the
    /// application.
    /// </remarks>
    public int MaximumAnimatedElementCount { get; }

    /// <summary>
    /// How many parts the value between two others can have during an animation. Beyond that, the
    /// value jumps from the first to the second one.
    /// </summary>
    /// <remarks>
    /// Two lists of different lengths repeat until both end at the same time. If one has 1,000
    /// entries and the other one 1,001, this would lead to a million of them.
    /// </remarks>
    public int MaximumInterpolatedPartCount { get; }

    /// <summary>
    /// How many style sheets can import each other in a row with <c>@import</c>. The default is 32.
    /// The engine ignores all rules of deeper ones.
    /// </summary>
    /// <remarks>Style sheets can import each other in a circle.</remarks>
    public int MaximumImportDepth { get; }

    /// <summary>
    /// How many different styles the engine keeps for a document, so that equal elements share
    /// them. The default is 10,000. A smaller number needs less memory for documents with very many
    /// different styles, and a larger one less time.
    /// </summary>
    public int MaximumCachedStyleCount { get; }

    /// <summary>Creates options. Every value that is left out has its default.</summary>
    /// <param name="maximumVariableLength">The number of characters, which is at least 1.</param>
    /// <param name="maximumVisitCount">The number of elements, which is at least 0.</param>
    /// <param name="maximumFunctionCallCount">The number of calls, which is at least 0.</param>
    /// <param name="maximumAnimatedElementCount">
    /// The number of elements with animations, which is at least 0.
    /// </param>
    /// <param name="maximumInterpolatedPartCount">
    /// The number of parts of a value, which is at least 1.
    /// </param>
    /// <param name="maximumImportDepth">
    /// The number of style sheets that import each other, which is at least 0.
    /// </param>
    /// <param name="maximumCachedStyleCount">The number of styles, which is at least 1.</param>
    public StyleOptions(
        int maximumVariableLength = DefaultMaximumVariableLength,
        int maximumVisitCount = DefaultMaximumVisitCount,
        int maximumFunctionCallCount = DefaultMaximumFunctionCallCount,
        int maximumAnimatedElementCount = DefaultMaximumAnimatedElementCount,
        int maximumInterpolatedPartCount = DefaultMaximumInterpolatedPartCount,
        int maximumImportDepth = DefaultMaximumImportDepth,
        int maximumCachedStyleCount = DefaultMaximumCachedStyleCount)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maximumVariableLength, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(maximumVisitCount);
        ArgumentOutOfRangeException.ThrowIfNegative(maximumFunctionCallCount);
        ArgumentOutOfRangeException.ThrowIfNegative(maximumAnimatedElementCount);
        ArgumentOutOfRangeException.ThrowIfLessThan(maximumInterpolatedPartCount, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(maximumImportDepth);
        ArgumentOutOfRangeException.ThrowIfLessThan(maximumCachedStyleCount, 1);
        MaximumImportDepth = maximumImportDepth;
        MaximumCachedStyleCount = maximumCachedStyleCount;
        MaximumVariableLength = maximumVariableLength;
        MaximumVisitCount = maximumVisitCount;
        MaximumFunctionCallCount = maximumFunctionCallCount;
        MaximumAnimatedElementCount = maximumAnimatedElementCount;
        MaximumInterpolatedPartCount = maximumInterpolatedPartCount;
    }
}
