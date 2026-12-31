using System;

namespace HyperText.Parsing;

/// <summary>What is wrong with an XML document, and where.</summary>
public sealed class XmlParseError
{
    /// <summary>A sentence for the reader.</summary>
    public string Message { get; }

    /// <summary>The line in the markup. The first one is 1.</summary>
    public int Line { get; }

    /// <summary>
    /// The number of the UTF-16 unit in the line. The first one is 1. For an error inside of an
    /// entity, this is the end of its name in the text.
    /// </summary>
    public int Column { get; }

    internal XmlParseError(string message, ReadOnlySpan<char> markupBefore)
    {
        Message = message;
        Line = markupBefore.Count('\n') + 1;
        Column = markupBefore.Length - markupBefore.LastIndexOf('\n');
    }

    /// <summary>Returns the place and the message.</summary>
    /// <returns>A text such as "Line 3, column 8: The value lacks quotation marks."</returns>
    public override string ToString()
    {
        return $"Line {Line}, column {Column}: {Message}";
    }
}
