namespace HyperText.Utilities.Formatting;

/// <summary>
/// Puts each block of a source on lines of its own, with an indentation for its depth, so that a
/// person can read it.
/// </summary>
/// <remarks>
/// <para>
/// Only white space changes. Mistakes in the source, such as missing end tags, stay as they are,
/// and every text is valid.
/// </para>
/// <para>
/// The result is for reading, and should not replace the original: in some places, white space has
/// a meaning. For example, it is visible with <c>white-space: pre</c>. The content of <c>pre</c>
/// and <c>textarea</c> does not change, and with
/// <see cref="SourceFormatOptions.KeepAttributeValues" />, the values of attributes do not either.
/// </para>
/// </remarks>
public static class SourceFormatter
{
    /// <summary>
    /// Formats HTML. The style sheets in <c>style</c> elements are formatted as well, and the lines
    /// of scripts only get another indentation.
    /// </summary>
    /// <param name="source">The HTML text.</param>
    /// <param name="options">The indentation, or null for the default.</param>
    /// <returns>The formatted text. Its new line breaks are U+000A.</returns>
    public static string FormatHtml(string source, SourceFormatOptions? options = null)
    {
        return MarkupFormatter.Format(source, false, options ?? new SourceFormatOptions());
    }

    /// <summary>
    /// Formats XML, for example an SVG file. An element such as <c>&lt;g/&gt;</c> is complete, and
    /// a prefix is possible, as in <c>svg:style</c>.
    /// </summary>
    /// <param name="source">The XML text.</param>
    /// <param name="options">The indentation, or null for the default.</param>
    /// <returns>The formatted text.</returns>
    public static string FormatXml(string source, SourceFormatOptions? options = null)
    {
        return MarkupFormatter.Format(source, true, options ?? new SourceFormatOptions());
    }

    /// <summary>
    /// Formats a style sheet. Each rule and each declaration starts on a new line.
    /// </summary>
    /// <param name="source">The style sheet.</param>
    /// <param name="options">The indentation, or null for the default.</param>
    /// <returns>The formatted text.</returns>
    public static string FormatStyleSheet(string source, SourceFormatOptions? options = null)
    {
        var text = new IndentedText(options ?? new SourceFormatOptions());
        StyleSheetFormatter.Add(source, text);
        return text.ToString();
    }
}
