using System.Threading;
using System.Threading.Tasks;
using HyperText.Painting.Loading;
using HyperText.Painting.Printing;
using HyperText.Parsing;

namespace HyperText.Controls.Html;

// Printing
public abstract partial class HtmlControl
{
    /// <summary>
    /// Lays out the displayed document in pages for printing. This happens in the background with a
    /// copy of the document, so the control stays as it is, and the user can go on.
    /// </summary>
    /// <param name="options">The paper and the like, or null for the default options.</param>
    /// <param name="cancellationToken">
    /// Cancels the preparation. The result is empty in this case.
    /// </param>
    /// <returns>
    /// The pages. The result is empty while the control does not display a document.
    /// </returns>
    public async Task<PaginatedDocument> Paginate(PrintOptions? options = null, CancellationToken cancellationToken = default)
    {
        if (_loadedDocument is not { } loadedDocument)
        {
            return new PaginatedDocument([], LoadOutcome.Complete);
        }

        var usedOptions = options ?? new PrintOptions();
        var settings = new PrintableDocument("")
        {
            ResourceProvider = ResourceProvider,
            ShowImagePlaceholders = ShowImagePlaceholders,
            DefaultFontFamily = DefaultFontFamily,
            SystemFontFamily = ApplicationFont.FamilyName,
            DefaultFontSize = DefaultFontSize,
            UserStyleSheet = UserStyleSheet,
            FieldTexts = FieldLabels,
            Limits = Limits,
        };
        var document = DocumentCopier.Copy(loadedDocument.Document, usedOptions.SelectionOnly);
        using var printer = new DocumentPrinter(document, loadedDocument.ParseOutcome is HtmlParseOutcome.Complete, settings, usedOptions);
        printer.CopyFiles(loadedDocument.Fonts, loadedDocument.Images, loadedDocument.Styles.ExternalSheets);
        return await printer.Run(cancellationToken);
    }
}
