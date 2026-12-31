using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HyperText.Layout.Pages;
using HyperText.Style.Rules;

namespace HyperText.Layout.Loading;

// Requests the files of a page from the application, and adds them to the page. The controls do
// this step by step instead, because they display the page at the same time.
internal sealed class ResourceLoader
{
    private readonly DocumentLayout _page;

    // The function of the application. It never fails.
    private readonly Func<ResourceRequest, CancellationToken, Task<ResourceContent?>> _load;

    // The URIs of style sheets that the application already knows about
    private readonly HashSet<string> _requestedSheets = new(StringComparer.Ordinal);

    public ResourceLoader(DocumentLayout page, Func<ResourceRequest, CancellationToken, Task<ResourceContent?>> load)
    {
        _page = page;
        _load = load;
    }

    // Requests everything that the last layout was missing. The result is true if there is
    // something new, which can refer to further files.
    public async Task<bool> LoadMissingFiles(CancellationToken cancellationToken)
    {
        var images = _page.Images.DequeueRequests();
        var fonts = _page.DocumentFonts.DequeueRequests();
        var sheets = _page.Styles.ExternalSheets.MissingSheets.Values.Where(sheet => _requestedSheets.Add(sheet.ResolvedUri)).ToList();
        var pendingImages = images.Select(request => AddImage(request, cancellationToken)).ToList();
        var pendingFonts = fonts.Select(request => AddFont(request, cancellationToken)).ToList();
        var pendingSheets = sheets.Select(sheet => LoadStyleSheet(sheet, cancellationToken)).ToList();
        await Task.WhenAll(pendingImages);
        await Task.WhenAll(pendingFonts);
        for (var i = 0; i < sheets.Count; i++)
        {
            _page.Styles.AddExternalSheet(sheets[i].ResolvedUri, await pendingSheets[i]);
        }

        return images.Count + fonts.Count + sheets.Count > 0 && !cancellationToken.IsCancellationRequested;
    }

    // Requests all files again that were not available.
    public void ForgetFailures()
    {
        _requestedSheets.Clear();
        _page.Styles.ForgetFailedSheets();
        _page.Images.ForgetFailures();
        _page.DocumentFonts.ForgetFailures();
    }

    private async Task AddFont(ResourceRequest request, CancellationToken cancellationToken)
    {
        if (await _load(request, cancellationToken) is { } content)
        {
            await Task.Run(() => _page.DocumentFonts.Add(request.ResolvedUri, content.Data));
        }
        else
        {
            _page.DocumentFonts.AddFailure(request.ResolvedUri);
        }
    }

    private async Task AddImage(ResourceRequest request, CancellationToken cancellationToken)
    {
        var content = await _load(request, cancellationToken);
        if (content is null)
        {
            _page.Images.AddFailure(request.ResolvedUri);
        }
        else if (content == ResourceContent.NotDownloaded)
        {
            _page.Images.Postpone(request.ResolvedUri);
        }
        else
        {
            await Task.Run(() => _page.Images.Add(request.ResolvedUri, content.Data));
        }
    }

    private async Task<string?> LoadStyleSheet(StyleSheetRequest sheet, CancellationToken cancellationToken)
    {
        var request = new ResourceRequest(ResourceKind.StyleSheet, sheet.Uri, sheet.ResolvedUri);
        return await _load(request, cancellationToken) is { } content
            ? StyleSheetDecoder.Decode(content.Data.Span, content.Encoding)
            : null;
    }
}
