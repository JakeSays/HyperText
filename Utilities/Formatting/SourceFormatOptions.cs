using System;

namespace HyperText.Utilities.Formatting;

/// <summary>How <see cref="SourceFormatter" /> formats a source.</summary>
public sealed class SourceFormatOptions
{
    private const int DefaultIndentationSize = 2;
    private const int DefaultMaximumDepth = 40;

    /// <summary>The number of spaces for each level.</summary>
    public int IndentationSize { get; }

    /// <summary>
    /// The number of levels from which on the indentation stays the same. In deeply nested markup,
    /// the lines would otherwise not have any space for their content, and the text could become
    /// many times larger.
    /// </summary>
    public int MaximumDepth { get; }

    /// <summary>
    /// Whether the values of attributes stay exactly as they are. If this is false, a tag with
    /// several lines becomes a single line, and all white space in its values becomes single
    /// spaces, too. This is easier to read, but changes a text such as a <c>title</c> with two
    /// lines.
    /// </summary>
    public bool KeepAttributeValues { get; }

    /// <summary>Creates options. Every value that is left out has its default.</summary>
    /// <param name="indentationSize">
    /// The number of spaces for each level, which can be 0. The default is 2.
    /// </param>
    /// <param name="maximumDepth">
    /// The number of levels with a larger indentation, which can be 0. The default is 40.
    /// </param>
    /// <param name="keepAttributeValues">
    /// Whether the values of attributes stay exactly as they are. The default is false.
    /// </param>
    public SourceFormatOptions(int indentationSize = DefaultIndentationSize, int maximumDepth = DefaultMaximumDepth, bool keepAttributeValues = false)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(indentationSize);
        ArgumentOutOfRangeException.ThrowIfNegative(maximumDepth);
        IndentationSize = indentationSize;
        MaximumDepth = maximumDepth;
        KeepAttributeValues = keepAttributeValues;
    }
}
