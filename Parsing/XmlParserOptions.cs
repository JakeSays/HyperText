using System;

namespace HyperText.Parsing;

/// <summary>The limits and rules of an <see cref="XmlParser" />.</summary>
public sealed class XmlParserOptions
{
    private const int DefaultMaximumNodeCount = 500_000;
    private const int DefaultMaximumExpandedLength = 10_000_000;

    /// <summary>The number of nodes at which the parser stops.</summary>
    /// <remarks>The last tag before the limit can still exceed it slightly.</remarks>
    public int MaximumNodeCount { get; }

    /// <summary>The number of characters from entities at which the parser stops.</summary>
    /// <remarks>
    /// A document can declare entities that contain each other. A few lines of markup are enough
    /// for billions of characters.
    /// </remarks>
    public int MaximumExpandedLength { get; }

    /// <summary>
    /// Whether a document with an error begins with a box that describes the error, as in Chrome.
    /// The rest of the document is what comes before the error.
    /// </summary>
    public bool ShowsErrors { get; }

    /// <summary>
    /// Creates the default options, with limits of 500,000 nodes and 10,000,000 characters.
    /// </summary>
    public XmlParserOptions()
        : this(DefaultMaximumNodeCount, DefaultMaximumExpandedLength, false)
    {
    }

    /// <summary>Creates options with other limits and rules.</summary>
    /// <param name="maximumNodeCount">
    /// The number of nodes at which the parser stops, which is at least 1.
    /// </param>
    /// <param name="maximumExpandedLength">
    /// The number of characters from entities at which the parser stops. With 0, a document cannot
    /// use any entities of its own.
    /// </param>
    /// <param name="showsErrors">Whether a document with an error describes that error.</param>
    public XmlParserOptions(int maximumNodeCount, int maximumExpandedLength, bool showsErrors)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maximumNodeCount, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(maximumExpandedLength);
        MaximumNodeCount = maximumNodeCount;
        MaximumExpandedLength = maximumExpandedLength;
        ShowsErrors = showsErrors;
    }
}
