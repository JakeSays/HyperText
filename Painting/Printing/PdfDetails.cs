namespace HyperText.Painting.Printing;

/// <summary>
/// Information about a PDF file that programs display, for example in the title of their window.
/// </summary>
public sealed class PdfDetails
{
    /// <summary>The title, for example the subject of an email message, or null.</summary>
    public string? Title { get; set; }

    /// <summary>The author, for example the sender of an email message, or null.</summary>
    public string? Author { get; set; }

    /// <summary>The topic of the content, or null.</summary>
    public string? Subject { get; set; }
}
