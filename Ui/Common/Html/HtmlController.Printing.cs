using System.Threading;
using System.Threading.Tasks;
using HyperText.Painting.Loading;
using HyperText.Painting.Printing;
using HyperText.Parsing;

namespace HyperText.Ui.Common.Html;

// Printing
public abstract partial class HtmlController
{
    internal async Task<PaginatedDocument> Paginate(PrintOptions? options = null, CancellationToken cancellationToken = default)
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
            SystemFontFamily = Host.SystemFontFamily,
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
