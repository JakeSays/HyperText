using System.Globalization;
using HyperText.Layout.Forms;
using HyperText.Painting.Loading;

namespace HyperText.Painting.Printing;

/// <summary>
/// A document for <see cref="PaginatedDocument.Create" />, which prints directly from the HTML
/// text. The settings are the same as those of a control.
/// </summary>
public sealed class PrintableDocument
{
    private const string DefaultFamily = "Times New Roman";
    private const double DefaultSize = 16;

    /// <summary>The HTML text.</summary>
    public string Markup { get; }

    /// <summary>The URI of the document for relative links, or null.</summary>
    public string? Uri { get; set; }

    /// <summary>
    /// Supplies images and other files. If it is null, only those in the document itself are
    /// printed.
    /// </summary>
    public ResourceProvider? ResourceProvider { get; set; }

    /// <summary>
    /// Whether an image that the application has not downloaded has a placeholder instead of the
    /// picture for a broken one. The default is true.
    /// </summary>
    public bool ShowImagePlaceholders { get; set; } = true;

    /// <summary>
    /// The font if the document does not choose one. The default is Times New Roman.
    /// </summary>
    public string DefaultFontFamily { get; set; } = DefaultFamily;

    /// <summary>
    /// The font for the word <c>system-ui</c>, for example the one of the application. If it is
    /// null, which is the default, this is the font of the operating system.
    /// </summary>
    public string? SystemFontFamily { get; set; }

    /// <summary>
    /// The size of the font if the document does not choose one. The default is 16.
    /// </summary>
    public double DefaultFontSize { get; set; } = DefaultSize;

    /// <summary>A style sheet with less weight than those of the document, or null.</summary>
    public string? UserStyleSheet { get; set; }

    /// <summary>
    /// The words that form fields contain in addition to the content of the document. They are in
    /// English, and the culture is that of the current thread.
    /// </summary>
    public FieldTexts FieldTexts { get; set; } = new() { Culture = CultureInfo.CurrentCulture };

    /// <summary>The limits for the document.</summary>
    public RenderingLimits Limits { get; set; } = RenderingLimits.Default;

    /// <summary>Creates a document.</summary>
    /// <param name="markup">The HTML text.</param>
    public PrintableDocument(string markup)
    {
        Markup = markup;
    }
}
