using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Std.Html.Controls.Html;
using Std.Html.Controls.Resources;
using Std.Html.Dom;
using Std.Html.Layout.Pagination;
using Std.Html.Painting.Fonts;
using Std.Html.Painting.Fonts.Web;
using Std.Html.Painting.Images;
using Std.Html.Painting.Pages;
using Std.Html.Parsing;
using Std.Html.Style.Environment;
using Std.Html.Style.Rules;

namespace Std.Html.Controls.Printing;

// Lays out a document in pages. The document must not be in use anywhere else.
internal sealed class DocumentPrinter : IDisposable
{
    private readonly PrintableDocument _message;
    private readonly PaperSettings _paper;
    private readonly bool _printsBackgrounds;
    private readonly PageRenderer _renderer;

    // Whether the text of the message contains everything.
    private readonly bool _isDocumentComplete;

    // The addresses of style sheets that the host already knows about
    private readonly HashSet<string> _requestedSheets = new(StringComparer.Ordinal);

    // The text of the message does not matter here, because the document already exists.
    public DocumentPrinter(Document document, bool isDocumentComplete, PrintableDocument printableDocument, PrintOptions options)
    {
        _message = printableDocument;
        _isDocumentComplete = isDocumentComplete;
        _paper = options.CreatePaper(printableDocument.Limits);
        _printsBackgrounds = options.PrintBackgrounds;
        var fonts = ApplicationFont.CreateSettings(printableDocument.DefaultFontFamily);
        var environment = new StyleEnvironment(
            DocumentPaginator.CreateMedia(_paper),
            null,
            PageRenderer.CreateMeasurer(fonts, FontRendering.Default),
            (float)printableDocument.DefaultFontSize);
        _renderer = new PageRenderer(document, environment, fonts, FontRendering.Default, printableDocument.Limits.CreateRenderingLimits())
        {
            Header = options.Header is null
                ? null
                : ParseHeader(options.Header, printableDocument.Limits),
            Texts = printableDocument.FieldLabels.Texts,
        };
        _renderer.Images.HasStillImages = true;
        _renderer.Images.IsBlocking = printableDocument.ResourceProvider is null;
        _renderer.Images.HasPlaceholders = printableDocument.ShowImagePlaceholders;
        _renderer.Fonts.IsBlocking = printableDocument.ResourceProvider is null;
        _renderer.Styles.ChangeUserSheet(options.CreateStyleSheet(printableDocument.UserStyleSheet));
    }

    public void Dispose()
    {
        _renderer.Dispose();
    }

    // Uses the files that a control already displays.
    public void CopyFiles(LoadedDocument loadedDocument)
    {
        _renderer.Fonts.CopyFiles(loadedDocument.Fonts);
        _renderer.Images.CopyImages(loadedDocument.Images);
        _renderer.Styles.ExternalSheets.Copy(loadedDocument.Styles.ExternalSheets);
    }

    // The provider gets its requests on the thread of the caller, and everything else happens in the background.
    public async Task<PaginatedDocument> Run(CancellationToken cancellationToken)
    {
        var pages = ImmutableArray<PrintedPage>.Empty;
        var isIncomplete = false;
        do
        {
            using var limit = new CancellationTokenSource(_message.Limits.MaximumLoadTime);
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
        while (await AddFiles(cancellationToken));

        if (cancellationToken.IsCancellationRequested)
        {
            return new PaginatedDocument([], LoadOutcome.Canceled);
        }

        var outcome = isIncomplete || !_isDocumentComplete
            ? LoadOutcome.Incomplete
            : LoadOutcome.Complete;
        return new PaginatedDocument(pages, outcome);
    }

    // An own document type at the start makes sure that the header does not fill the page like some old documents.
    private static Document ParseHeader(string header, HtmlLimits limits)
    {
        const string DocumentType = "<!DOCTYPE html>";
        return new HtmlParser(limits.Parser).ParseDocument(DocumentType + header, CancellationToken.None).Document;
    }

    // Requests everything from the host that the last layout was missing. The result tells whether there is something new.
    private async Task<bool> AddFiles(CancellationToken cancellationToken)
    {
        if (_message.ResourceProvider is not { } provider)
        {
            return false;
        }

        var images = _renderer.Images.DequeueRequests();
        var fonts = _renderer.Fonts.DequeueRequests();
        var sheets = _renderer.Styles.ExternalSheets.MissingAddresses.Where(_requestedSheets.Add).ToList();
        var pendingImages = images.Select(request => AddImage(provider, request, cancellationToken)).ToList();
        var pendingFonts = fonts.Select(request => AddFont(provider, request, cancellationToken)).ToList();
        var pendingSheets = sheets.Select(address => LoadStyleSheet(provider, address, cancellationToken)).ToList();
        await Task.WhenAll(pendingImages);
        await Task.WhenAll(pendingFonts);
        for (var i = 0; i < sheets.Count; i++)
        {
            _renderer.Styles.AddExternalSheet(sheets[i], await pendingSheets[i]);
        }

        return images.Count + fonts.Count + sheets.Count > 0 && !cancellationToken.IsCancellationRequested;
    }

    private async Task AddFont(ResourceProvider provider, WebFontRequest font, CancellationToken cancellationToken)
    {
        var request = new ResourceRequest(ResourceKind.Font, font.Text, font.Address, null, null);
        if (await HtmlControl.LoadFile(provider, request, cancellationToken) is { } content)
        {
            await Task.Run(() => _renderer.Fonts.Add(request.Address, content.Data));
        }
        else
        {
            _renderer.Fonts.AddFailure(request.Address);
        }
    }

    private async Task AddImage(ResourceProvider provider, ImageRequest image, CancellationToken cancellationToken)
    {
        var request = new ResourceRequest(ResourceKind.Image, image.Text, image.Address, image.Width, image.Height);
        var content = await HtmlControl.LoadFile(provider, request, cancellationToken);
        if (content is null)
        {
            _renderer.Images.AddFailure(request.Address);
        }
        else if (content == ResourceContent.NotDownloaded)
        {
            _renderer.Images.Postpone(request.Address);
        }
        else
        {
            await Task.Run(() => _renderer.Images.Add(request.Address, content.Data));
        }
    }

    private static async Task<string?> LoadStyleSheet(ResourceProvider provider, string address, CancellationToken cancellationToken)
    {
        var request = new ResourceRequest(ResourceKind.StyleSheet, address, address, null, null);
        return await HtmlControl.LoadFile(provider, request, cancellationToken) is { } content
            ? StyleSheetDecoder.Decode(content.Data.Span, content.Charset)
            : null;
    }
}
