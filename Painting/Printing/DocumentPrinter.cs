using System;
using System.Collections.Immutable;
using System.Threading;
using System.Threading.Tasks;
using HyperText.Dom;
using HyperText.Fonts;
using HyperText.Fonts.Web;
using HyperText.Layout.Loading;
using HyperText.Layout.Pagination;
using HyperText.Painting.Images;
using HyperText.Painting.Loading;
using HyperText.Painting.Pages;
using HyperText.Parsing;
using HyperText.Style.Environment;
using HyperText.Style.Rules;

namespace HyperText.Painting.Printing;

// Lays out a document in pages. The document must not be in use anywhere else.
internal sealed class DocumentPrinter : IDisposable
{
    private readonly PrintableDocument _settings;
    private readonly PaperSettings _paper;
    private readonly bool _printsBackgrounds;
    private readonly PageRenderer _renderer;

    // This is null if only the files in the document itself are available.
    private readonly ResourceLoader? _loader;

    // Whether the document contains all of its text.
    private readonly bool _isDocumentComplete;

    // The text in the settings does not matter here, because the document already exists.
    public DocumentPrinter(Document document, bool isDocumentComplete, PrintableDocument settings, PrintOptions options)
    {
        _settings = settings;
        _isDocumentComplete = isDocumentComplete;
        _paper = options.CreatePaper(settings.Limits);
        _printsBackgrounds = options.PrintBackgrounds;
        var fonts = new FontSettings(settings.DefaultFontFamily, systemInterface: settings.SystemFontFamily);
        var environment = new StyleEnvironment(
            DocumentPaginator.CreateMedia(_paper),
            null,
            PageRenderer.CreateMeasurer(fonts, FontRendering.Default),
            (float)settings.DefaultFontSize);
        _renderer = new PageRenderer(document, environment, fonts, FontRendering.Default, settings.Limits)
        {
            Header = options.Header is null
                ? null
                : ParseHeader(options.Header, settings.Limits),
            Texts = settings.FieldTexts,
        };
        _renderer.Images.HasStillImages = true;
        _renderer.Images.IsBlocking = settings.ResourceProvider is null;
        _renderer.Images.HasPlaceholders = settings.ShowImagePlaceholders;
        _renderer.Fonts.IsBlocking = settings.ResourceProvider is null;
        _renderer.Styles.ChangeUserSheet(options.CreateStyleSheet(settings.UserStyleSheet));
        _loader = settings.ResourceProvider is { } provider
            ? new ResourceLoader(_renderer, provider.LoadSafely)
            : null;
    }

    public void Dispose()
    {
        _renderer.Dispose();
    }

    // Uses the files that another page already displays.
    public void CopyFiles(WebFontStore fonts, ImageStore images, StyleSheetStore sheets)
    {
        _renderer.Fonts.CopyFiles(fonts);
        _renderer.Images.CopyImages(images);
        _renderer.Styles.ExternalSheets.Copy(sheets);
    }

    // The provider gets its requests on the thread of the caller, and everything else happens in
    // the background.
    public async Task<PaginatedDocument> Run(CancellationToken cancellationToken)
    {
        var pages = ImmutableArray<PrintedPage>.Empty;
        var isIncomplete = false;
        do
        {
            using var limit = new CancellationTokenSource(_settings.Limits.MaximumLoadTime);
            using var preparation = CancellationTokenSource.CreateLinkedTokenSource(limit.Token, cancellationToken);
            var token = preparation.Token;
            try
            {
                pages = await Task.Run(() => _renderer.RenderPages(_paper, _printsBackgrounds, out isIncomplete, token));
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                var reason = cancellationToken.IsCancellationRequested
                    ? LoadOutcome.Canceled
                    : LoadOutcome.TimedOut;
                return new PaginatedDocument([], reason);
            }
        }
        while (_loader is not null && await _loader.LoadMissingFiles(cancellationToken));

        if (cancellationToken.IsCancellationRequested)
        {
            return new PaginatedDocument([], LoadOutcome.Canceled);
        }

        var outcome = isIncomplete || !_isDocumentComplete
            ? LoadOutcome.Incomplete
            : LoadOutcome.Complete;
        return new PaginatedDocument(pages, outcome);
    }

    // An own document type at the start makes sure that the header does not fill the page like some
    // old documents.
    private static Document ParseHeader(string header, RenderingLimits limits)
    {
        const string DocumentType = "<!DOCTYPE html>";
        return new HtmlParser(limits.Parser).ParseDocument(DocumentType + header, CancellationToken.None).Document;
    }
}
