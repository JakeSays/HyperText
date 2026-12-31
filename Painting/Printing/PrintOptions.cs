using System;
using System.Text;
using HyperText.Layout.Pagination;
using HyperText.Style.Pagination;

namespace HyperText.Painting.Printing;

/// <summary>
/// How a document appears on paper. The defaults for margins, scale and backgrounds are the same as
/// in Chrome. All lengths are in units of 1/96 inch.
/// </summary>
/// <remarks>
/// Changes have an effect on the next document that is laid out, and not on pages that exist
/// already.
/// </remarks>
public sealed class PrintOptions
{
    // Chrome rounds one centimeter down to 28 points, 72 for an inch. With another number, some
    // pages would end at other lines.
    private const double DefaultMargin = 28 / 72d * 96;

    // The number is in the middle of the lower margin, unless the document has something else
    // there.
    private const string PageNumberRule = "@page { @bottom-center { content: counter(page) ' / ' counter(pages); font: 12px sans-serif; color: black } }";

    /// <summary>
    /// The size of the paper. The default is Letter or A4, depending on the region of the user.
    /// </summary>
    public PaperSize PaperSize { get; set; } = PaperSize.Default;

    /// <summary>
    /// Whether the longer side of the paper is at the top. A document can choose this with an
    /// <c>@page</c> rule as well.
    /// </summary>
    public bool IsLandscape { get; set; }

    /// <summary>
    /// The margins of each page. If they are null, which is the default, they have about one
    /// centimeter, and <c>@page</c> rules in the document can change them. Otherwise, these margins
    /// win over the document.
    /// </summary>
    public PageMargins? Margins { get; set; }

    /// <summary>
    /// The width of the edge that the printer cannot print on. It only has an effect on documents
    /// with the property <c>page-margin-safety</c>.
    /// </summary>
    public double UnprintableMargin { get; set; }

    /// <summary>
    /// Whether a page has the size from the <c>@page</c> rules of the document, which is useful for
    /// a PDF file. By default, such a page shrinks until it fits on the paper.
    /// </summary>
    public bool UseCssPageSize { get; set; }

    /// <summary>
    /// Makes the content larger or smaller, but not the margins. The default is 1.
    /// </summary>
    public double Scale { get; set; } = 1;

    /// <summary>
    /// How much a document can shrink that is wider than the page. The default is 1.5, which makes
    /// everything a third smaller. What does not fit even then is cut off.
    /// </summary>
    public double MaximumShrinkFactor { get; set; } = PaperSettings.DefaultMaximumShrinkFactor;

    /// <summary>
    /// Includes the background colors and background images of the document. By default, they are
    /// left out to save ink.
    /// </summary>
    public bool PrintBackgrounds { get; set; }

    /// <summary>
    /// HTML above the document on the first page, or null. An email program can display the sender
    /// and the subject there. The styles of the header and of the document do not affect each
    /// other.
    /// </summary>
    public string? Header { get; set; }

    /// <summary>
    /// A style sheet of the application, or null, for example for the content of the margins. Its
    /// rules have less weight than those of the document, except for important ones.
    /// </summary>
    public string? StyleSheet { get; set; }

    /// <summary>
    /// Displays the number of each page and the number of all pages in the middle of the lower
    /// margin.
    /// </summary>
    public bool ShowPageNumbers { get; set; }

    /// <summary>
    /// Prints only the selected part of the document. The option only has an effect if a control
    /// displays the document and something is selected.
    /// </summary>
    public bool SelectionOnly { get; set; }

    // The rules of the application come last, so that they can change those for the page numbers.
    internal string? CreateStyleSheet(string? userStyleSheet)
    {
        var text = new StringBuilder();
        if (ShowPageNumbers)
        {
            text.Append(PageNumberRule);
        }

        text.Append(userStyleSheet).Append('\n').Append(StyleSheet);
        return text.Length == 1
            ? null
            : text.ToString();
    }

    internal PaperSettings CreatePaper(RenderingLimits limits)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(Scale);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaximumShrinkFactor);
        ArgumentOutOfRangeException.ThrowIfNegative(UnprintableMargin);
        var width = IsLandscape
            ? Math.Max(PaperSize.Width, PaperSize.Height)
            : PaperSize.Width;
        var height = IsLandscape
            ? Math.Min(PaperSize.Width, PaperSize.Height)
            : PaperSize.Height;
        var margins = Margins ?? new PageMargins(DefaultMargin);
        var defaults = new PageDefaults(
            (float)width,
            (float)height,
            (float)margins.Top,
            (float)margins.Right,
            (float)margins.Bottom,
            (float)margins.Left,
            Margins is not null);
        return new PaperSettings(
            defaults,
            (float)UnprintableMargin,
            UseCssPageSize,
            (float)Scale,
            (float)MaximumShrinkFactor,
            limits.MaximumPageCount);
    }
}
